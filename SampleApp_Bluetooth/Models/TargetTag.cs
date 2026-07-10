using Microsoft.Maui.Graphics;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace SampleApp_Bluetooth.Models
{
    public class TargetTag : INotifyPropertyChanged
    {
        private string _tagId = string.Empty;
        private double _progress;
        private string _distanceText = "0%";
        private Color _progressColor = Colors.Red;
        private Color _textColor = Colors.Red;

        public DateTime LastSeenTime { get; set; } = DateTime.MinValue;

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

        public double Progress
        {
            get => _progress;
            set
            {
                if (_progress != value)
                {
                    _progress = value;
                    OnPropertyChanged();
                    UpdateColors();
                }
            }
        }

        public string DistanceText
        {
            get => _distanceText;
            set
            {
                if (_distanceText != value)
                {
                    _distanceText = value;
                    OnPropertyChanged();
                }
            }
        }

        public Color ProgressColor
        {
            get => _progressColor;
            set
            {
                if (_progressColor != value)
                {
                    _progressColor = value;
                    OnPropertyChanged();
                }
            }
        }

        public Color TextColor
        {
            get => _textColor;
            set
            {
                if (_textColor != value)
                {
                    _textColor = value;
                    OnPropertyChanged();
                }
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        private string _productName = string.Empty;
        private int _quantity = 1;

        public string ProductName
        {
            get => _productName;
            set
            {
                if (_productName != value)
                {
                    _productName = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(HasProductInfo));
                }
            }
        }

        public int Quantity
        {
            get => _quantity;
            set
            {
                if (_quantity != value)
                {
                    _quantity = value;
                    OnPropertyChanged();
                }
            }
        }

        public bool HasProductInfo => !string.IsNullOrEmpty(ProductName);


        private void UpdateColors()
        {
            DistanceText = $"{(int)(_progress * 100)}%";
            
            if (_progress > 0.7)
            {
                ProgressColor = Colors.Green;
                TextColor = Colors.Green;
            }
            else if (_progress > 0.3)
            {
                ProgressColor = Colors.Orange;
                TextColor = Colors.Orange;
            }
            else
            {
                ProgressColor = Colors.Red;
                TextColor = Colors.Red;
            }
        }
    }
}
