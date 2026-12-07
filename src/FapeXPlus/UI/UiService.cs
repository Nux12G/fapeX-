using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using FapeXPlus.Core;
using FapeXPlus.Models;

namespace FapeXPlus.UI
{
    public sealed class ToastItem
    {
        public string Title { get; set; }
        public string Message { get; set; }
        public string Glyph { get; set; }
        public Brush Accent { get; set; }
    }

    public sealed class ConfirmRequest
    {
        public string Title { get; set; }
        public string Message { get; set; }
        public string OkText { get; set; }
    }

    public sealed class BusyState
    {
        public bool Visible { get; set; }
        public string Title { get; set; }
        public string Text { get; set; }
        public double Progress { get; set; }
        public bool IsIndeterminate { get; set; }
    }

    public sealed class UiService
    {
        private readonly ObservableCollection<ToastItem> _toasts = new ObservableCollection<ToastItem>();
        private readonly DispatcherTimer _toastTimer;

        public UiService()
        {
            _toastTimer = new DispatcherTimer();
            _toastTimer.Interval = TimeSpan.FromSeconds(4.2);
            _toastTimer.Tick += delegate
            {
                _toastTimer.Stop();
                if (_toasts.Count > 0)
                {
                    _toasts.RemoveAt(0);
                }

                if (_toasts.Count > 0)
                {
                    _toastTimer.Start();
                }
            };
        }

        public ObservableCollection<ToastItem> Toasts
        {
            get { return _toasts; }
        }

        public bool IsBusy { get; private set; }

        public event Func<ConfirmRequest, Task<bool>> ConfirmRequested;
        public event Action<BusyState> BusyChanged;

        public void Toast(string title, string message, ToastKind kind)
        {
            if (!Application.Current.Dispatcher.CheckAccess())
            {
                Application.Current.Dispatcher.BeginInvoke(new Action(delegate { Toast(title, message, kind); }));
                return;
            }

            string glyph;
            string brushKey;
            switch (kind)
            {
                case ToastKind.Success:
                    glyph = "\uE73E";
                    brushKey = "GreenBrush";
                    break;
                case ToastKind.Warning:
                    glyph = "\uE7BA";
                    brushKey = "AmberBrush";
                    break;
                case ToastKind.Error:
                    glyph = "\uE711";
                    brushKey = "RedBrush";
                    break;
                default:
                    glyph = "\uE946";
                    brushKey = "AccentBrush";
                    break;
            }

            Brush accent = Application.Current.Resources[brushKey] as Brush;
            _toasts.Add(new ToastItem { Title = title, Message = message, Glyph = glyph, Accent = accent });
            while (_toasts.Count > 4)
            {
                _toasts.RemoveAt(0);
            }

            _toastTimer.Stop();
            _toastTimer.Start();
        }

        public async Task<bool> ConfirmAsync(string title, string message, string okText = "继续")
        {
            Func<ConfirmRequest, Task<bool>> handler = ConfirmRequested;
            if (handler == null)
            {
                return true;
            }

            try
            {
                return await handler(new ConfirmRequest { Title = title, Message = message, OkText = okText });
            }
            catch (Exception ex)
            {
                AppLog.Error("确认对话框失败", ex);
                return false;
            }
        }

        public void BeginBusy(string title, string text)
        {
            IsBusy = true;
            SetBusy(new BusyState { Visible = true, Title = title, Text = text, Progress = 0, IsIndeterminate = true });
        }

        public void UpdateBusy(string text, double progress = -1)
        {
            SetBusy(new BusyState
            {
                Visible = true,
                Title = "正在应用更改",
                Text = text,
                Progress = progress < 0 ? 0 : progress,
                IsIndeterminate = progress < 0
            });
        }

        public void EndBusy()
        {
            IsBusy = false;
            SetBusy(new BusyState { Visible = false });
        }

        private void SetBusy(BusyState state)
        {
            if (!Application.Current.Dispatcher.CheckAccess())
            {
                Application.Current.Dispatcher.BeginInvoke(new Action(delegate { SetBusy(state); }));
                return;
            }

            Action<BusyState> handler = BusyChanged;
            if (handler != null)
            {
                handler(state);
            }
        }
    }
}
