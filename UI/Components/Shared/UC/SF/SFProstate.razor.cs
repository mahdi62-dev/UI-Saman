using BLL;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using System.Collections.Generic;
using System.Linq;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Threading.Tasks;
using UI.APK;
using ADR = BLL.ADR;
using SFForm = BLL.SFForm;


namespace UI.Components.Shared.UC.SF
{
    public partial class SFProstate : ComponentBase
    {
        #region Inject

        [Inject] private IJSRuntime JSRuntime { get; set; } = default!;
        [Inject] protected NavigationManager NavigationManager { get; set; } = default!;
        [Inject] protected AppDataState _AppDataState { get; set; } = default!;

        #endregion

        #region Fields / Parameters

        protected BLL.Models.SFForm _form = new BLL.Models.SFForm();
        protected SFForm _bllSFForm = new SFForm();
        protected bool PanelVisible, _EnableSave = true;
        protected string LoadingPanelText;
        protected bool _PopupReportDialogVisible { get; set; } = false;
        [Parameter] public int SFRecID { get; set; } = -1;
        [Parameter] public EventCallback<int> SFRecIDChanged { get; set; }
        [Parameter] public EventCallback OnSFClose { get; set; }

        protected Toast MyToast = default!;

        [Parameter] public int EncID { get; set; }
        [Parameter] public string Date { get; set; } = string.Empty;

        protected bool _PopupVisible = true;

        protected ProstateModel _Model = new ProstateModel();

        protected List<IPSSQuestion> _IPSSQuestionsBefore = new List<IPSSQuestion>();
        protected List<IPSSQuestion> _IPSSQuestionsAfter = new List<IPSSQuestion>();

        protected List<ScoreItem> _ScoreItems = new List<ScoreItem>
        {
            new ScoreItem(0, "هیچ"),
            new ScoreItem(1, "۱/۵ موارد"),
            new ScoreItem(2, "کمتر از نصف"),
            new ScoreItem(3, "نصف موارد"),
            new ScoreItem(4, "بیشتر از نصف"),
            new ScoreItem(5, "تقریباً همیشه")
        };


        protected List<ScoreItem> _QoLItems = new List<ScoreItem>
        {
            new ScoreItem(0, "عالی"),
            new ScoreItem(1, "خوب"),
            new ScoreItem(2, "راضی"),
            new ScoreItem(3, "نسبتاً راضی"),
            new ScoreItem(4, "بد"),
            new ScoreItem(5, "ناراضی"),
            new ScoreItem(6, "خیلی بد")
        };


        protected List<ScoreItemAfter> _QoLItemsAfter = new List<ScoreItemAfter>
        {
            new ScoreItemAfter(0, "عالی"),
            new ScoreItemAfter(1, "خوب"),
            new ScoreItemAfter(2, "راضی"),
            new ScoreItemAfter(3, "نسبتاً راضی"),
            new ScoreItemAfter(4, "بد"),
            new ScoreItemAfter(5, "ناراضی"),
            new ScoreItemAfter(6, "خیلی بد")
        };

        protected List<ScoreItem> _YesNoItems = new List<ScoreItem>
        {
            new ScoreItem(1, "دارد"),
            new ScoreItem(0, "ندارد")
        };

        protected List<ScoreItem> _DoneNotDoneItems = new List<ScoreItem>
        {
            new ScoreItem(1, "انجام شد"),
            new ScoreItem(0, "انجام نشد")
        };

        #endregion

        #region Lifecycle

        protected override void OnParametersSet()
        {
            OnInitialized();
        }

        private async Task SFClose()
        {
            await OnSFClose.InvokeAsync();
        }

        protected override void OnInitialized()
        {
            InitializeQuestionLists();
            Load();
        }  

        #endregion

        #region Load / Save

        protected void Load()
        {
            ResetScreenModels();

            _form = new BLL.Models.SFForm();
            _form.EncID = _AppDataState.EncCur.EncID;

            if (_AppDataState.PageState.PageID > 0)
            {
                _form.CRUD = 1;
                _form.FormID = 40;
                _form.PageID = _AppDataState.PageState.PageID;
                _form.ServiceCode = _AppDataState.DrState.SRID;
                _form = _bllSFForm.SFFormCRUD(_form);
            }

            if (SFRecID > 0)
            {
                _form.CRUD = 1;
                _form.ID = SFRecID;
                _form.EncID = 0;
                _form = _bllSFForm.SFFormCRUD(_form);
            }

            //var request = new BLL.Models.SFForm
            //{
            //    CRUD = 1,
            //    EncID = EncID,
            //    FormID = 40
            //};

            //_form = _bllSFForm.SFFormCRUD(request) ?? new BLL.Models.SFForm();

            if (string.IsNullOrWhiteSpace(_form.F1))
                return;

            ProstateFormJsonModel? data = null;

            try
            {
                data = JsonSerializer.Deserialize<ProstateFormJsonModel>(_form.F1);
            }
            catch
            {
                data = null;
            }

            if (data == null)
                return;

            // سازگاری با ساختار جدید
            if (data.PatientInfo != null)
            {
                _Model.PatientName = data.PatientInfo.PatientName ?? string.Empty;
                _Model.FileNumber = data.PatientInfo.FileNumber ?? string.Empty;
                _Model.NationalId = data.PatientInfo.NationalId ?? string.Empty;
                _Model.BirthDate = data.PatientInfo.BirthDate ?? string.Empty;
            }

            if (data.PreOperationExam != null)
            {

                _Model.UnderlyingDisease = data.PreOperationExam.UnderlyingDisease ?? string.Empty;
                _Model.ProstateSize = data.PreOperationExam.ProstateSize ?? string.Empty;
                _Model.PVR = data.PreOperationExam.PVR ?? string.Empty;
                _Model.PSA = data.PreOperationExam.PSA ?? string.Empty;
                _Model.FreePSA = data.PreOperationExam.FreePSA ?? string.Empty;

                _Model.HasCatheter = data.PreOperationExam.HasCatheter;
                _Model.NoCatheter = data.PreOperationExam.NoCatheter;

                _Model.IncontinenceYes = data.PreOperationExam.IncontinenceYes;
                _Model.IncontinenceNo = data.PreOperationExam.IncontinenceNo;

                _Model.TakingMedicineYes = data.PreOperationExam.TakingMedicineYes;
                _Model.TakingMedicineNo = data.PreOperationExam.TakingMedicineNo;

                _Model.PressureDropYes = data.PreOperationExam.PressureDropYes;
                _Model.PressureDropNo = data.PreOperationExam.PressureDropNo;

                _Model.SexualComplicationYes = data.PreOperationExam.SexualComplicationYes;
                _Model.SexualComplicationNo = data.PreOperationExam.SexualComplicationNo;

            }

            if (data.Procedure != null)
            {
                _Model.Procedure.ProcedureTitle = data.Procedure.ProcedureTitle ?? string.Empty;
                _Model.Procedure.InterventionDate = data.Procedure.InterventionDate ?? string.Empty;
                _Model.Procedure.MaterialUsed = data.Procedure.MaterialUsed ?? string.Empty;

                _Model.Procedure.RightIntIliacArteryDone = data.Procedure.RightIntIliacArteryDone;
                _Model.Procedure.RightIntIliacArteryNotDone = data.Procedure.RightIntIliacArteryNotDone;

                _Model.Procedure.LeftIntIliacArteryDone = data.Procedure.LeftIntIliacArteryDone;
                _Model.Procedure.LeftIntIliacArteryNotDone = data.Procedure.LeftIntIliacArteryNotDone;

                _Model.Procedure.RightProstaticArteryDone = data.Procedure.RightProstaticArteryDone;
                _Model.Procedure.RightProstaticArteryNotDone = data.Procedure.RightProstaticArteryNotDone;

                _Model.Procedure.LeftProstaticArteryDone = data.Procedure.LeftProstaticArteryDone;
                _Model.Procedure.LeftProstaticArteryNotDone = data.Procedure.LeftProstaticArteryNotDone;
            }


            if (data.QualityOfLife != null)
            {
                _Model.QoLScore = data.QualityOfLife.Score;
            }

            if (data.QualityOfLifeAfter != null)
            {
                // اصلاح شده: خواندن از Score (چون در ساختار جدید در Score ذخیره میکنیم)
                _Model.QoLScoreAfter = data.QualityOfLifeAfter.Score;
            }


            if (data.IPSSBefore?.Answers != null && data.IPSSBefore.Answers.Count > 0)
            {
                ApplyAnswers(_IPSSQuestionsBefore, data.IPSSBefore.Answers);
            }
            else if (data.IPSS?.Answers != null && data.IPSS.Answers.Count > 0)
            {
                ApplyAnswers(_IPSSQuestionsBefore, data.IPSS.Answers);
            }

            if (data.IPSSAfter?.Answers != null && data.IPSSAfter.Answers.Count > 0)
            {
                ApplyAnswers(_IPSSQuestionsAfter, data.IPSSAfter.Answers);
            }
        }

        protected async Task AsyncSave()
        {
            var jsonModel = new ProstateFormJsonModel
            {
                PatientInfo = new PatientInfoJsonModel
                {
                    PatientName = _Model.PatientName,
                    FileNumber = _Model.FileNumber,
                    NationalId = _Model.NationalId,
                    BirthDate = _Model.BirthDate
                },

                PreOperationExam = new PreOperationExamJsonModel
                {
                    UnderlyingDisease = _Model.UnderlyingDisease,
                    ProstateSize = _Model.ProstateSize,
                    PVR = _Model.PVR,
                    PSA = _Model.PSA,
                    FreePSA = _Model.FreePSA,

                    HasCatheter = _Model.HasCatheter,
                    NoCatheter = _Model.NoCatheter,

                    IncontinenceYes = _Model.IncontinenceYes,
                    IncontinenceNo = _Model.IncontinenceNo,


                    TakingMedicineYes = _Model.TakingMedicineYes,
                    TakingMedicineNo = _Model.TakingMedicineNo,

                    PressureDropYes = _Model.PressureDropYes,
                    PressureDropNo = _Model.PressureDropNo,

                    SexualComplicationYes = _Model.SexualComplicationYes,
                    SexualComplicationNo = _Model.SexualComplicationNo,


                },

                Procedure = new ProcedureJsonModel
                {
                    ProcedureTitle = _Model.Procedure.ProcedureTitle,
                    InterventionDate = _Model.Procedure.InterventionDate,
                    MaterialUsed = _Model.Procedure.MaterialUsed,

                    RightIntIliacArteryDone = _Model.Procedure.RightIntIliacArteryDone,
                    RightIntIliacArteryNotDone = _Model.Procedure.RightIntIliacArteryNotDone,

                    LeftIntIliacArteryDone = _Model.Procedure.LeftIntIliacArteryDone,
                    LeftIntIliacArteryNotDone = _Model.Procedure.LeftIntIliacArteryNotDone,

                    RightProstaticArteryDone = _Model.Procedure.RightProstaticArteryDone,
                    RightProstaticArteryNotDone = _Model.Procedure.RightProstaticArteryNotDone,

                    LeftProstaticArteryDone = _Model.Procedure.LeftProstaticArteryDone,
                    LeftProstaticArteryNotDone = _Model.Procedure.LeftProstaticArteryNotDone
                },

                IPSSBefore = BuildIPSSSection(_IPSSQuestionsBefore),
                IPSSAfter = BuildIPSSSection(_IPSSQuestionsAfter),

                QualityOfLife = new QualityOfLifeJsonModel
                {
                    Score = _Model.QoLScore,
                    Text = GetQoLText(_Model.QoLScore)
                },

                QualityOfLifeAfter = new QualityOfLifeJsonModel
                {
                    Score = _Model.QoLScoreAfter,
                    Text = GetQoLText(_Model.QoLScoreAfter) // حالا GetQoLText درست کار میکند
                }
            };

            var jsonOptions = new JsonSerializerOptions
            {
                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            };

            _form.F1 = JsonSerializer.Serialize(jsonModel, jsonOptions);


            _form.CRUD = 0;
            if (_form.ID > 0)
                _form.CRUD = 2;

            if (SFRecID == -1)
            {
                _form.EncID = _AppDataState.EncCur.EncID;
                _form.PageID = _AppDataState.PageState.PageID;
                _form.ServiceCode = _AppDataState.DrState.SRID;
            }

            _form.CentID = 1;
            _form.FormID = 40;
            _form.UserPersID = _AppDataState.Oper.OperPersID;

            _form = _bllSFForm.SFFormCRUD(_form) ?? _form;

            MyToast?.ToastShow("ذخیره گردید", null);

            Load();

            await Task.CompletedTask;
        }
        private async Task AsyncPrint()
        {
            _EnableSave = false;
            LoadingPanelText = "در حال ایجاد گزارش ...";
            PanelVisible = true;

            await Task.Run(() => DoPrint());
            PanelVisible = false;

            _PopupReportDialogVisible = true;
            _EnableSave = true;
        }

        protected void DoPrint()
        {
        }

        protected void DoCancel()
        {
            if (SFRecID == -1) NavigationManager.NavigateTo("./Page");

            if (SFRecID >= 0) SFClose();
        }


        #endregion

        #region Helpers

        protected int GetTotal(List<IPSSQuestion> list)
        {
            return list != null ? list.Sum(x => x.SelectedScore) : 0;
        }

        private void InitializeQuestionLists()
        {
            _IPSSQuestionsBefore = CreateDefaultIPSSQuestions();
            _IPSSQuestionsAfter = CreateDefaultIPSSQuestions();
        }

        private void ResetScreenModels()
        {
            _Model = new ProstateModel();
            InitializeQuestionLists();
        }

        private List<IPSSQuestion> CreateDefaultIPSSQuestions()
        {
            return new List<IPSSQuestion>
            {
                new IPSSQuestion(1, "۱-۱۲: چند بار اتفاق افتاده که پس از ادرار کردن احساس کنید مثانه را کاملاً خالی نکرده‌اید؟"),
                new IPSSQuestion(2, "۲-۱۲: چند بار اتفاق افتاده که کمتر از دو ساعت پس از ادرار کردن مجبور شده‌اید دوباره ادرار کنید؟"),
                new IPSSQuestion(3, "۳-۱۲: چند بار اتفاق افتاده که در حین ادرار کردن، ادرارتان قطع و وصل شود؟"),
                new IPSSQuestion(4, "۴-۱۲: چند بار اتفاق افتاده که نتوانید ادرار کردن خود را عقب بیندازید؟ فوریت"),
                new IPSSQuestion(5, "۵-۱۲: چند بار اتفاق افتاده که جریان ادرارتان از قبل باریک‌تر شده باشد؟"),
                new IPSSQuestion(6, "۶-۱۲: چند بار اتفاق افتاده که برای شروع ادرار کردن زور بزنید؟"),
                new IPSSQuestion(7, "۷-۱۲: چند بار اتفاق افتاده که شب‌ها برای ادرار کردن از خواب بیدار شوید؟")
            };
        }

        private void ApplyAnswers(List<IPSSQuestion> questions, List<IPSSAnswerJsonModel> answers)
        {
            if (questions == null || answers == null)
                return;

            foreach (var question in questions)
            {
                question.SelectedScore = 0;
            }

            foreach (var answer in answers)
            {
                var question = questions.FirstOrDefault(x => x.ID == answer.QuestionId);
                if (question != null)
                {
                    question.SelectedScore = answer.Score;
                }
            }
        }

        private IPSSSectionJsonModel BuildIPSSSection(List<IPSSQuestion> questions)
        {
            var section = new IPSSSectionJsonModel
            {
                TotalScore = GetTotal(questions)
            };

            if (questions != null)
            {
                section.Answers = questions.Select(q => new IPSSAnswerJsonModel
                {
                    QuestionId = q.ID,
                    QuestionText = q.Text,
                    Score = q.SelectedScore
                }).ToList();
            }

            return section;
        }

        private string GetQoLText(int score)
        {
            var item = _QoLItems.FirstOrDefault(x => x.Value == score);
            return item != null ? item.Text : string.Empty;
        }

        #endregion

        #region Models

        public class ProstateModel
        {
            public string PatientName { get; set; } = string.Empty;
            public string FileNumber { get; set; } = string.Empty;
            public string NationalId { get; set; } = string.Empty;
            public string BirthDate { get; set; } = string.Empty;

            public string UnderlyingDisease { get; set; } = string.Empty;

            public string ProstateSize { get; set; } = string.Empty;
            public string PVR { get; set; } = string.Empty;
            public string PSA { get; set; } = string.Empty;
            public string FreePSA { get; set; } = string.Empty;

            public bool HasCatheter { get; set; }
            public bool NoCatheter { get; set; }
            public bool IncontinenceYes { get; set; }
            public bool IncontinenceNo { get; set; }
            public bool TakingMedicineYes { get; set; }
            public bool TakingMedicineNo { get; set; }
            public bool PressureDropYes { get; set; }
            public bool PressureDropNo { get; set; }
            public bool SexualComplicationYes { get; set; }
            public bool SexualComplicationNo { get; set; }

            public int CatheterStatus
            {
                get
                {
                    if (HasCatheter) return 1;
                    if (NoCatheter) return 0;
                    return -1;
                }
                set
                {
                    HasCatheter = value == 1;
                    NoCatheter = value == 0;
                }
            }

            public int IncontinenceStatus
            {
                get
                {
                    if (IncontinenceYes) return 1;
                    if (IncontinenceNo) return 0;
                    return -1;
                }
                set
                {
                    IncontinenceYes = value == 1;
                    IncontinenceNo = value == 0;
                }
            }

            public int TakingMedicine
            {
                get
                {
                    if (TakingMedicineYes) return 1;
                    if (TakingMedicineNo) return 0;
                    return -1;
                }
                set
                {
                    TakingMedicineYes = value == 1;
                    TakingMedicineNo = value == 0;
                }
            }
            public int PressureDrop
            {
                get
                {
                    if (PressureDropYes) return 1;
                    if (PressureDropNo) return 0;
                    return -1;
                }
                set
                {
                    PressureDropYes = value == 1;
                    PressureDropNo = value == 0;
                }
            }

            public int SexualComplication
            {
                get
                {
                    if (SexualComplicationYes) return 1;
                    if (SexualComplicationNo) return 0;
                    return -1;
                }
                set
                {
                    SexualComplicationYes = value == 1;
                    SexualComplicationNo = value == 0;
                }
            }

            public int QoLScore { get; set; }
            public int QoLScoreAfter { get; set; }

            public ProcedureModel Procedure { get; set; } = new ProcedureModel();
        }

        public class ProcedureModel
        {
            public string ProcedureTitle { get; set; } = string.Empty;
            public string InterventionDate { get; set; } = string.Empty;
            public string MaterialUsed { get; set; } = string.Empty;

            public bool RightIntIliacArteryDone { get; set; }
            public bool RightIntIliacArteryNotDone { get; set; }

            public bool LeftIntIliacArteryDone { get; set; }
            public bool LeftIntIliacArteryNotDone { get; set; }

            public bool RightProstaticArteryDone { get; set; }
            public bool RightProstaticArteryNotDone { get; set; }

            public bool LeftProstaticArteryDone { get; set; }
            public bool LeftProstaticArteryNotDone { get; set; }

            public int RightIntIliacArteryStatus
            {
                get
                {
                    if (RightIntIliacArteryDone) return 1;
                    if (RightIntIliacArteryNotDone) return 0;
                    return -1;
                }
                set
                {
                    RightIntIliacArteryDone = value == 1;
                    RightIntIliacArteryNotDone = value == 0;
                }
            }

            public int LeftIntIliacArteryStatus
            {
                get
                {
                    if (LeftIntIliacArteryDone) return 1;
                    if (LeftIntIliacArteryNotDone) return 0;
                    return -1;
                }
                set
                {
                    LeftIntIliacArteryDone = value == 1;
                    LeftIntIliacArteryNotDone = value == 0;
                }
            }

            public int RightProstaticArteryStatus
            {
                get
                {
                    if (RightProstaticArteryDone) return 1;
                    if (RightProstaticArteryNotDone) return 0;
                    return -1;
                }
                set
                {
                    RightProstaticArteryDone = value == 1;
                    RightProstaticArteryNotDone = value == 0;
                }
            }

            public int LeftProstaticArteryStatus
            {
                get
                {
                    if (LeftProstaticArteryDone) return 1;
                    if (LeftProstaticArteryNotDone) return 0;
                    return -1;
                }
                set
                {
                    LeftProstaticArteryDone = value == 1;
                    LeftProstaticArteryNotDone = value == 0;
                }
            }
        }

        public class IPSSQuestion
        {
            public int ID { get; set; }
            public string Text { get; set; } = string.Empty;
            public int SelectedScore { get; set; }

            public IPSSQuestion()
            {
            }

            public IPSSQuestion(int id, string text)
            {
                ID = id;
                Text = text;
                SelectedScore = 0;
            }
        }

        public class ScoreItem
        {
            public int Value { get; set; }
            public string Text { get; set; } = string.Empty;

            public ScoreItem()
            {
            }

            public ScoreItem(int value, string text)
            {
                Value = value;
                Text = text;
            }


        }

        public class ScoreItemAfter
        {
            public int Value { get; set; }
            public string Text { get; set; } = string.Empty;

            public ScoreItemAfter()
            {
            }

            public ScoreItemAfter(int value, string text)
            {
                Value = value;
                Text = text;
            }


        }

        public class ProstateFormJsonModel
        {
            public PatientInfoJsonModel PatientInfo { get; set; } = new PatientInfoJsonModel();
            public PreOperationExamJsonModel PreOperationExam { get; set; } = new PreOperationExamJsonModel();

            public ProcedureJsonModel Procedure { get; set; } = new ProcedureJsonModel();

            public IPSSSectionJsonModel IPSSBefore { get; set; } = new IPSSSectionJsonModel();
            public IPSSSectionJsonModel IPSSAfter { get; set; } = new IPSSSectionJsonModel();

            public QualityOfLifeJsonModel QualityOfLife { get; set; } = new QualityOfLifeJsonModel();
            public QualityOfLifeJsonModel QualityOfLifeAfter { get; set; } = new QualityOfLifeJsonModel();

            // برای سازگاری با JSON قدیمی
            public IPSSSectionJsonModel IPSS { get; set; } = new IPSSSectionJsonModel();
        }

        public class PatientInfoJsonModel
        {
            public string PatientName { get; set; } = string.Empty;
            public string FileNumber { get; set; } = string.Empty;
            public string NationalId { get; set; } = string.Empty;
            public string BirthDate { get; set; } = string.Empty;
        }

        public class PreOperationExamJsonModel
        {

            public string UnderlyingDisease { get; set; } = string.Empty;

            public string ProstateSize { get; set; } = string.Empty;
            public string PVR { get; set; } = string.Empty;
            public string PSA { get; set; } = string.Empty;
            public string FreePSA { get; set; } = string.Empty;

            public bool HasCatheter { get; set; }
            public bool NoCatheter { get; set; }
            public bool IncontinenceYes { get; set; }
            public bool IncontinenceNo { get; set; }
            public bool TakingMedicineYes { get; set; }
            public bool PressureDropYes { get; set; }
            public bool SexualComplicationYes { get; set; }
            public bool TakingMedicineNo { get; set; }
            public bool PressureDropNo { get; set; }
            public bool SexualComplicationNo { get; set; }


        }

        public class ProcedureJsonModel
        {
            public string ProcedureTitle { get; set; } = string.Empty;
            public string InterventionDate { get; set; } = string.Empty;
            public string MaterialUsed { get; set; } = string.Empty;

            public bool RightIntIliacArteryDone { get; set; }
            public bool RightIntIliacArteryNotDone { get; set; }

            public bool LeftIntIliacArteryDone { get; set; }
            public bool LeftIntIliacArteryNotDone { get; set; }

            public bool RightProstaticArteryDone { get; set; }
            public bool RightProstaticArteryNotDone { get; set; }

            public bool LeftProstaticArteryDone { get; set; }
            public bool LeftProstaticArteryNotDone { get; set; }
        }

        public class IPSSSectionJsonModel
        {
            public int TotalScore { get; set; }
            public List<IPSSAnswerJsonModel> Answers { get; set; } = new List<IPSSAnswerJsonModel>();
        }

        public class IPSSAnswerJsonModel
        {
            public int QuestionId { get; set; }
            public string QuestionText { get; set; } = string.Empty;
            public int Score { get; set; }
        }

        public class QualityOfLifeJsonModel
        {
            public int Score { get; set; } // هم برای قبل و هم برای بعد از همین استفاده کنید
            public string Text { get; set; } = string.Empty;
        }
    }

        #endregion
}

