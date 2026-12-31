let recorder = null;
let stream = null;
let chunks = [];
let dotnetRef = null;
let pendingWav = null;
let pendingAudioUrl = '';
let cancelRequested = false;

export async function startRecording(dotNetObject, language = 'fa') {
    if (!navigator.mediaDevices?.getUserMedia || !window.MediaRecorder) {
        throw new Error('مرورگر ضبط صوت را پشتیبانی نمی‌کند.');
    }
    if (recorder && recorder.state !== 'inactive') {
        throw new Error('ضبط دیگری در جریان است.');
    }

    dotnetRef = dotNetObject;
    cancelRequested = false;
    pendingWav = null;
    await notifyStage('مرحله ۱: درخواست مجوز میکروفون…');
    stream = await navigator.mediaDevices.getUserMedia({ audio: { echoCancellation: true, noiseSuppression: true } });
    chunks = [];

    const preferred = ['audio/webm;codecs=opus', 'audio/webm', 'audio/mp4'];
    const mimeType = preferred.find(type => MediaRecorder.isTypeSupported(type));
    recorder = mimeType ? new MediaRecorder(stream, { mimeType }) : new MediaRecorder(stream);

    recorder.ondataavailable = event => {
        if (event.data && event.data.size > 0) chunks.push(event.data);
    };

    recorder.onerror = async () => {
        await notifyError('خطا هنگام ضبط صدا در مرورگر.');
        cleanup();
    };

    recorder.onstop = async () => {
        if (cancelRequested) {
            cleanup();
            return;
        }
        try {
            const recorded = new Blob(chunks, { type: recorder?.mimeType || 'audio/webm' });
            if (!recorded.size) throw new Error('مرحله ضبط: فایل صوتی خالی است.');

            await notifyStage(`مرحله ۲: ${Math.round(recorded.size / 1024)} KB ضبط شد؛ در حال تبدیل به WAV…`);
            const wav = await browserBlobToMono16kWav(recorded);
            clearPendingAudio();
            pendingWav = wav;
            await notifyStage(`مرحله ۳: WAV آماده شد (${Math.round(wav.size / 1024)} KB)؛ در حال ارسال به برنامه…`);
            await sendWavToServer(wav, language, 'lvef-voice.wav');
        } catch (error) {
            const message = error?.name === 'AbortError'
                ? 'درخواست بیش از ۱۰ دقیقه طول کشید و متوقف شد.'
                : (error?.message || 'تشخیص گفتار انجام نشد.');
            await notifyError(message);
        } finally {
            cleanup();
        }
    };

    recorder.start();
    await notifyStage('در حال ضبط؛ عبارت نمونه: «کسر جهشی چهل و پنج درصد، ذخیره».');
}

export function stopRecording() {
    if (recorder && recorder.state !== 'inactive') recorder.stop();
}

export function cancelRecordingAndDiscard() {
    cancelRequested = true;
    clearPendingAudio();
    if (recorder && recorder.state !== 'inactive') {
        try { recorder.stop(); } catch { }
    }
    cleanup();
}

export function discardPendingEchoAudio() {
    clearPendingAudio();
}

function clearPendingAudio() {
    pendingWav = null;
    if (pendingAudioUrl) URL.revokeObjectURL(pendingAudioUrl);
    pendingAudioUrl = '';
}

export function hasPendingEchoAudio() {
    return !!pendingWav && pendingWav.size > 0;
}

export function getPendingEchoAudioUrl() {
    if (!pendingWav || pendingWav.size === 0) return '';
    if (!pendingAudioUrl) pendingAudioUrl = URL.createObjectURL(pendingWav);
    return pendingAudioUrl;
}

export async function savePendingEchoAudio(encID, pageID, userPersID) {
    if (!pendingWav || pendingWav.size === 0)
        throw new Error('فایل WAV ضبط/انتخاب‌شده در حافظه موجود نیست؛ دوباره ضبط یا انتخاب کن.');
    if (pendingWav.size > 15 * 1024 * 1024)
        throw new Error('فایل صوتی از سقف ۱۵ مگابایت بیشتر است.');
    if (!encID || !pageID)
        throw new Error('شناسهٔ مراجعه و صفحه برای ذخیرهٔ صوت معتبر نیست.');

    const form = new FormData();
    form.append('audio', pendingWav, `PETVoice_${encID}_${pageID}.wav`);
    form.append('encID', String(encID));
    form.append('pageID', String(pageID));
    form.append('userPersID', String(userPersID || 0));
    const response = await fetch('/api/localvoice/save-echo-audio', {
        method: 'POST', body: form, credentials: 'same-origin'
    });
    const body = await response.text();
    if (!response.ok) {
        let traceId = '';
        try { traceId = JSON.parse(body).traceId || ''; } catch { }
        console.error('Echo audio save failed:', response.status, body);
        throw new Error(`ذخیرهٔ صوت انجام نشد${traceId ? `؛ کد پیگیری ${traceId}` : ` (HTTP ${response.status})`}.`);
    }
    let result;
    try { result = JSON.parse(body); } catch { throw new Error('پاسخ ذخیرهٔ صوت از سرور معتبر نبود.'); }
    if (result.saved !== true) throw new Error('سرور تأیید ذخیرهٔ فایل صوتی را برنگرداند.');
    pendingWav = null;
    return true;
}

export async function fetchSavedEchoAudioList(encID) {
    const response = await fetch(`/api/localvoice/echo-audio/list?encID=${encodeURIComponent(encID)}`, {
        credentials: 'same-origin', cache: 'no-store'
    });
    if (!response.ok) throw new Error('Audio list could not be loaded.');
    return await response.text();
}

export async function deleteSavedEchoAudio(eaid, encID, userPersID) {
    if (!window.confirm('این فایل صوتی به‌طور کامل از دیتابیس حذف شود؟')) return false;
    const url = `/api/localvoice/echo-audio/${encodeURIComponent(eaid)}?encID=${encodeURIComponent(encID)}&userPersID=${encodeURIComponent(userPersID || 0)}`;
    const response = await fetch(url, { method: 'DELETE', credentials: 'same-origin' });
    if (response.status === 409) return false;
    if (!response.ok) throw new Error('Audio delete failed.');
    return true;
}

export function clearEchoVoiceHighlights() {
    document.querySelectorAll('[data-voice-field].voice-field--changed, [data-voice-field].voice-field--ambiguous')
        .forEach(element => element.classList.remove('voice-field--changed', 'voice-field--ambiguous'));
}

export function applyEchoVoiceHighlights(changedProperties, ambiguousProperties) {
    clearEchoVoiceHighlights();
    const changed = new Set((changedProperties || []).map(x => String(x).toLowerCase()));
    const ambiguous = new Set((ambiguousProperties || []).map(x => String(x).toLowerCase()));
    document.querySelectorAll('[data-voice-field]').forEach(element => {
        const keys = (element.getAttribute('data-voice-field') || '').toLowerCase().split(',').map(x => x.trim());
        if (keys.some(key => changed.has(key))) element.classList.add('voice-field--changed');
        else if (keys.some(key => ambiguous.has(key))) element.classList.add('voice-field--ambiguous');
    });
}

export async function transcribeSelectedFile(inputElement, dotNetObject, language = 'en') {
    dotnetRef = dotNetObject;
    const file = inputElement?.files?.[0];
    if (!file) {
        await notifyError('No audio file was selected.');
        return;
    }
    inputElement.value = '';
    try {
        await notifyStage(`Selected ${file.name} (${Math.round(file.size / 1024)} KB); converting audio locally…`);
        const wav = await browserBlobToMono16kWav(file);
        clearPendingAudio();
        pendingWav = wav;
        await notifyStage(`WAV ready (${Math.round(wav.size / 1024)} KB); sending to the local app…`);
        await sendWavToServer(wav, language, 'echo-report.wav');
    } catch (error) {
        await notifyError(error?.message || 'Audio file transcription failed.');
    }
}

async function sendWavToServer(wav, language, filename) {
    if (wav.size > 15 * 1024 * 1024) {
        throw new Error('Converted WAV exceeds the 15 MB pilot limit. Record a shorter report or split it by section.');
    }
    const form = new FormData();
    form.append('audio', wav, filename);
    form.append('language', language === 'en' ? 'en' : 'fa');

    const controller = new AbortController();
    const startedAt = Date.now();
    const timeoutId = setTimeout(() => controller.abort(), 10 * 60 * 1000);
    const progressId = setInterval(() => {
        const elapsed = Math.floor((Date.now() - startedAt) / 1000);
        notifyStage(`Waiting for local server; model may be loading or transcribing. Elapsed: ${elapsed}s…`);
    }, 15000);
    let response;
    try {
        response = await fetch('/api/localvoice/transcribe', {
            method: 'POST', body: form, credentials: 'same-origin', signal: controller.signal
        });
    } finally {
        clearTimeout(timeoutId);
        clearInterval(progressId);
    }

    const body = await response.text();
    if (!response.ok) throw new Error(`Server returned HTTP ${response.status}${body ? ': ' + body : '.'}`);
    if (!body.trim()) throw new Error('The server returned an empty response. Check server logs.');

    let result;
    try { result = JSON.parse(body); }
    catch { throw new Error('The server response was not valid JSON.'); }
    if (!result.text || !String(result.text).trim()) throw new Error('No transcript was returned.');

    await dotnetRef?.invokeMethodAsync('OnVoiceTextReceived', result.text);
}

async function browserBlobToMono16kWav(blob) {
    const AudioContextType = window.AudioContext || window.webkitAudioContext;
    if (!AudioContextType) throw new Error('مرحله تبدیل: مرورگر AudioContext را پشتیبانی نمی‌کند.');

    const context = new AudioContextType();
    try {
        await notifyStage('مرحله تبدیل ۲الف: رمزگشایی صدای ضبط‌شده…');
        const decoded = await context.decodeAudioData(await blob.arrayBuffer());
        const mono = mixToMono(decoded);
        await notifyStage('مرحله تبدیل ۲ب: تبدیل به صوت تک‌کانالهٔ 16kHz…');
        const samples = resampleLinear(mono, decoded.sampleRate, 16000);
        return encodePcm16Wav(samples, 16000);
    } finally {
        await context.close();
    }
}

function mixToMono(audioBuffer) {
    const length = audioBuffer.length;
    const channels = audioBuffer.numberOfChannels;
    const mono = new Float32Array(length);
    for (let ch = 0; ch < channels; ch++) {
        const data = audioBuffer.getChannelData(ch);
        for (let i = 0; i < length; i++) mono[i] += data[i] / channels;
    }
    return mono;
}

function resampleLinear(input, inputRate, outputRate) {
    if (inputRate === outputRate) return input;
    const outputLength = Math.max(1, Math.round(input.length * outputRate / inputRate));
    const output = new Float32Array(outputLength);
    const ratio = inputRate / outputRate;
    for (let i = 0; i < outputLength; i++) {
        const position = i * ratio;
        const left = Math.floor(position);
        const right = Math.min(left + 1, input.length - 1);
        const weight = position - left;
        output[i] = input[left] * (1 - weight) + input[right] * weight;
    }
    return output;
}

function encodePcm16Wav(samples, sampleRate) {
    const bytesPerSample = 2;
    const dataLength = samples.length * bytesPerSample;
    const buffer = new ArrayBuffer(44 + dataLength);
    const view = new DataView(buffer);
    const writeText = (offset, text) => {
        for (let i = 0; i < text.length; i++) view.setUint8(offset + i, text.charCodeAt(i));
    };

    writeText(0, 'RIFF');
    view.setUint32(4, 36 + dataLength, true);
    writeText(8, 'WAVE');
    writeText(12, 'fmt ');
    view.setUint32(16, 16, true);
    view.setUint16(20, 1, true);
    view.setUint16(22, 1, true);
    view.setUint32(24, sampleRate, true);
    view.setUint32(28, sampleRate * bytesPerSample, true);
    view.setUint16(32, bytesPerSample, true);
    view.setUint16(34, 16, true);
    writeText(36, 'data');
    view.setUint32(40, dataLength, true);

    let offset = 44;
    for (let i = 0; i < samples.length; i++, offset += 2) {
        const s = Math.max(-1, Math.min(1, samples[i]));
        view.setInt16(offset, s < 0 ? s * 0x8000 : s * 0x7fff, true);
    }
    return new Blob([buffer], { type: 'audio/wav' });
}

async function notifyStage(stage) {
    try { await dotnetRef?.invokeMethodAsync('OnVoiceStageChanged', stage); } catch { }
}

async function notifyError(message) {
    try { await dotnetRef?.invokeMethodAsync('OnVoiceError', message); } catch { }
}

function cleanup() {
    if (stream) {
        for (const track of stream.getTracks()) track.stop();
    }
    stream = null;
    recorder = null;
    chunks = [];
}
