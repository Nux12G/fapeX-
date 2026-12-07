using FapeXPlus.Core;

namespace FapeXPlus.Models
{
    public sealed class ManagedService : ObservableObject
    {
        private bool _selected;
        private int _currentStart;

        public string Name { get; set; }
        public string DisplayName { get; set; }
        public string Description { get; set; }
        public int RecommendedStart { get; set; }
        public int DefaultStart { get; set; }
        public TweakRisk Risk { get; set; }
        public bool Running { get; set; }

        public int CurrentStart
        {
            get { return _currentStart; }
            set
            {
                if (Set(ref _currentStart, value))
                {
                    OnPropertyChanged("CurrentLabel");
                    OnPropertyChanged("IsAtRecommended");
                }
            }
        }

        public bool Selected
        {
            get { return _selected; }
            set { Set(ref _selected, value); }
        }

        public string CurrentLabel
        {
            get { return FapeXPlus.Services.ServiceManager.GetStartLabelForValue(CurrentStart); }
        }

        public string RecommendedLabel
        {
            get { return FapeXPlus.Services.ServiceManager.GetStartLabelForValue(RecommendedStart); }
        }

        public string RiskLabel
        {
            get
            {
                switch (Risk)
                {
                    case TweakRisk.Advanced:
                        return "进阶";
                    case TweakRisk.Experimental:
                        return "实验性";
                    default:
                        return "安全";
                }
            }
        }

        public bool IsAtRecommended
        {
            get { return CurrentStart == RecommendedStart; }
        }
    }
}
