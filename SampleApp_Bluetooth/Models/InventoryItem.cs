using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace SampleApp_Bluetooth.Models
{
    public enum InventoryStatus
    {
        Expected,
        Found,
        NotExpected
    }

    public class InventoryItem : INotifyPropertyChanged
    {
        private string _tagId = string.Empty;
        private string _productName = string.Empty;
        private bool _isSelected;
        private InventoryStatus _status = InventoryStatus.Expected;

        public string TagId
        {
            get => _tagId;
            set
            {
                if (_tagId != value)
                {
                    _tagId = value;
                    OnPropertyChanged();
                }
            }
        }

        public string ProductName
        {
            get => _productName;
            set
            {
                if (_productName != value)
                {
                    _productName = value;
                    OnPropertyChanged();
                }
            }
        }

        public bool IsSelected
        {
            get => _isSelected;
            set
            {
                if (_isSelected != value)
                {
                    _isSelected = value;
                    OnPropertyChanged();
                }
            }
        }

        public InventoryStatus Status
        {
            get => _status;
            set
            {
                if (_status != value)
                {
                    _status = value;
                    OnPropertyChanged();
                }
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
