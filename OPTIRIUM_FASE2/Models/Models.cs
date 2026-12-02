using System;
using OPTIRIUM_FASE2.Helpers;

namespace OPTIRIUM_FASE2.Models
{
    public class RestorePoint
    {
        public string Name { get; set; }
        public string Note { get; set; }
        public DateTime Created { get; set; }
        public bool IsNew { get; set; }
        public string WhenText
        {
            get
            {
                string day = Created.Date == DateTime.Today ? "hoy" : (Created.Date == DateTime.Today.AddDays(-1) ? "ayer" : Created.ToString("dd/MM"));
                return "Creado " + day + " a las " + Created.ToString("HH:mm") + " · " + Note;
            }
        }
    }

    public class HistoryItem
    {
        public string Title { get; set; }
        public string Description { get; set; }
        public string Badge { get; set; }
        public string Result { get; set; }
        public string Icon { get; set; }
        public string Tone { get; set; }
        public DateTime Time { get; set; }
        public bool HasBadge { get { return !string.IsNullOrEmpty(Badge); } }
        public string TimeText
        {
            get { return (Time.Date == DateTime.Today ? "Hoy" : Time.ToString("dd/MM")) + " a las " + Time.ToString("HH:mm"); }
        }
    }

    public class PauseItem : ViewModelBase
    {
        private bool _isPaused = true;
        public string Id { get; set; } = string.Empty;
        public string Title { get; set; }
        public string Description { get; set; }
        public string Benefit { get; set; }
        public string Icon { get; set; }
        public string Tone { get; set; }
        public int Mb { get; set; }
        public bool IsPaused
        {
            get { return _isPaused; }
            set { if (SetProperty(ref _isPaused, value)) OnPropertyChanged("StatusText"); }
        }
        public string StatusText { get { return _isPaused ? "Pausado" : "Activo"; } }
    }

    public class CleanItem : ViewModelBase
    {
        private bool _isSelected = true;
        private bool _isCleaned;
        private int _sizeMb;
        private string _customSizeText;

        public string Id { get; set; } = string.Empty;
        public string Title { get; set; }
        public string Description { get; set; }
        public string Icon { get; set; }
        public int SizeMb
        {
            get { return _sizeMb; }
            set
            {
                if (SetProperty(ref _sizeMb, value))
                {
                    OnPropertyChanged("SizeText");
                }
            }
        }
        public string CustomSizeText
        {
            get { return _customSizeText; }
            set
            {
                if (SetProperty(ref _customSizeText, value))
                {
                    OnPropertyChanged("SizeText");
                }
            }
        }
        public string SizeText
        {
            get
            {
                if (!string.IsNullOrEmpty(_customSizeText)) return _customSizeText;
                if (_sizeMb < 0) return "No disponible";
                return "~" + _sizeMb + " MB";
            }
        }
        public bool IsSelected
        {
            get { return _isSelected; }
            set { SetProperty(ref _isSelected, value); }
        }
        public bool IsCleaned
        {
            get { return _isCleaned; }
            set { if (SetProperty(ref _isCleaned, value)) OnPropertyChanged("IsPending"); }
        }
        public bool IsPending { get { return !_isCleaned; } }
    }

    public class CleanResult
    {
        public int PackagesRemoved { get; set; }
        public long TempBytesCleaned { get; set; }
        public System.Collections.Generic.List<string> CleanedIds { get; set; } = new System.Collections.Generic.List<string>();
        public bool Success => CleanedIds.Count > 0 || TempBytesCleaned > 0;
    }

    public class TaskTile : ViewModelBase
    {
        private bool _isGrouped;
        public string Label { get; set; }
        public bool IsGrouped { get { return _isGrouped; } set { SetProperty(ref _isGrouped, value); } }
    }

    public class StepItem
    {
        public int Number { get; set; }
        public string Overline { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public string ButtonText { get; set; }
        public bool IsDone { get; set; }
        public bool IsCurrent { get; set; }
        public string PageKey { get; set; }
        public System.Windows.Input.ICommand Command { get; set; }
    }

    public class NavItem
    {
        public string Title { get; set; }
        public string Icon { get; set; }
        public string Key { get; set; }
        public ViewModelBase ViewModel { get; set; }
    }
}
