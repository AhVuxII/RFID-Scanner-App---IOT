using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace SampleApp_Bluetooth.Models
{
    public class SelectableTag : INotifyPropertyChanged
    {
        private string _tagId = string.Empty;
        private bool _isSelected;
        private short _rssi;
        private int _count;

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

        public short Rssi
        {
            get => _rssi;
            set
            {
                if (_rssi != value)
                {
                    _rssi = value;
                    OnPropertyChanged();
                }
            }
        }

        public int Count
        {
            get => _count;
            set
            {
                if (_count != value)
                {
                    _count = value;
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
