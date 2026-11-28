using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using DynamicIsland.Services;
using OpenIsland;

namespace DynamicIsland;

/// <summary>OpenCode AI Hub tab: sessions, models, live SSE streaming, diffs, permission prompts, completion chime &amp; toast.</summary>
public partial class MainWindow
{
    private static readonly TimeSpan OpenCodeTaskToastThreshold = TimeSpan.FromSeconds(15);

    private OpenCodeService? _openCode;
    private Chime? _chime;
    private bool _wasOpenCodeBusy;
    private DateTime? _openCodeTaskStartedUtc;
    private string? _announcedPermissionId;
    private bool _confirmDeleteSession;
    private long _renderedMsgRevision = -1;
    private long _renderedDiffRevision = -1;
    private string? _expandedDiffFile;
    private string _sessionFilter = "";

    private void InitOpenCode()
    {
        _chime = new Chime();
        _openCode = new OpenCodeService();
        _openCode.StateChanged += () => Dispatcher.BeginInvoke(OnOpenCodeStateChanged);
        RefreshOpenCodeUi();
    }

    private void ShutdownOpenCode()
    {
        try { _openCode?.Dispose(); } catch { }
        _openCode = null;
    }

    private void OnOpenCodeStateChanged()
    {
        if (_openCode == null) return;

        bool busy = _openCode.IsBusy;
        if (busy && !_wasOpenCodeBusy)
            _openCodeTaskStartedUtc = _openCode.TaskStartedAtUtc ?? DateTime.UtcNow;

        if (_wasOpenCodeBusy && !busy && _openCode.IsConnected)
        {
            if (_settings.OpenCodeTaskChime) _chime?.Play();
            TimeSpan elapsed = _openCodeTaskStartedUtc is { } started ? DateTime.UtcNow - started : TimeSpan.Zero;
            if (_settings.OpenCodeTaskToast && elapsed >= OpenCodeTaskToastThreshold)
                ShowToast("\uE945", "OpenCode", L.T("Задача завершена"), () => OpenTab(TabOpenCode),
                    (Brush)FindResource("Accent"), ms: 6000, keep: true);
            _openCodeTaskStartedUtc = null;
        }
        _wasOpenCodeBusy = busy;

        OpenCodePermissionInfo? perm = _openCode.PendingPermission;
        if (perm != null && perm.Id != _announcedPermissionId)
        {
            _announcedPermissionId = perm.Id;
            if (!(_mode == Mode.Expanded && TabOpenCode.IsChecked == true))
                ShowToast("\uE945", L.T("OpenCode просит разрешение"), perm.Action, () => OpenTab(TabOpenCode),
                    (Brush)FindResource("Warm"), ms: 8000, keep: true);
        }
        else if (perm == null)
        {
            _announcedPermissionId = null;
        }

        if (_mode == Mode.Expanded && TabOpenCode.IsChecked == true)
            RefreshOpenCodeUi();
    }

    private void RefreshOpenCodeUi()
    {
        if (_openCode == null) return;

        bool online = _openCode.IsConnected;
        OpenCodeOfflinePanel.Visibility = online ? Visibility.Collapsed : Visibility.Visible;
        OpenCodeChatTile.Visibility = online ? Visibility.Visible : Visibility.Collapsed;
        OpenCodeInput.IsEnabled = online;
        OpenCodeSendBtn.IsEnabled = online;
        OpenCodeDiffButton.Visibility = online ? Visibility.Visible : Visibility.Collapsed;
        OpenCodeNewSessionBtn.IsEnabled = online;
        OpenCodeDeleteSessionBtn.IsEnabled = online && _openCode.SelectedSessionId != null;

        OpenCodeStatusDot.Fill = (Brush)FindResource(_openCode.IsBusy ? "Warm" : online ? "Accent" : "Danger");
        OpenCodeSessionTitle.Text = string.IsNullOrWhiteSpace(_openCode.SessionTitle)
            ? (online ? L.T("Сессия OpenCode") : L.T("Офлайн"))
            : _openCode.SessionTitle;
        OpenCodeModelName.Text = _openCode.ModelName;

        bool busy = _openCode.IsBusy;
        OpenCodeSendBtn.Visibility = busy ? Visibility.Collapsed : Visibility.Visible;
        OpenCodeStopBtn.Visibility = busy ? Visibility.Visible : Visibility.Collapsed;

        OpenCodePermissionInfo? perm = _openCode.PendingPermission;
        if (perm != null)
        {
            OpenCodePermissionPanel.Visibility = Visibility.Visible;
            OpenCodePermAction.Text = perm.Action;
            OpenCodePermDetail.Text = string.IsNullOrWhiteSpace(perm.Message)
                ? string.Join(", ", perm.Resources)
                : perm.Message;
        }
        else
        {
            OpenCodePermissionPanel.Visibility = Visibility.Collapsed;
        }

        if (!string.IsNullOrWhiteSpace(_openCode.LastError))
        {
            OpenCodeStatusLine.Text = _openCode.LastError;
            OpenCodeStatusLine.Visibility = Visibility.Visible;
        }
        else if (busy)
        {
            OpenCodeStatusLine.Text = _openCode.StatusText;
            OpenCodeStatusLine.Visibility = Visibility.Visible;
        }
        else
        {
            OpenCodeStatusLine.Visibility = Visibility.Collapsed;
        }

        OpenCodeOlderButton.Visibility = _openCode.HasOlderMessages ? Visibility.Visible : Visibility.Collapsed;
        OpenCodeOlderButton.IsEnabled = !_openCode.IsLoadingOlderMessages;

        long rev = _openCode.MessagesRevision;
        if (rev != _renderedMsgRevision)
        {
            _renderedMsgRevision = rev;
            RenderOpenCodeMessages();
        }

        if (OpenCodeSessionOverlay.Visibility == Visibility.Visible) RenderSessionOverlay();
        if (OpenCodeDiffOverlay.Visibility == Visibility.Visible) RenderDiffOverlay();
    }

    private void RenderOpenCodeMessages()
    {
        if (_openCode == null) return;
        OpenCodeMessagesPanel.Children.Clear();
        IReadOnlyList<OpenCodeMessage> msgs = _openCode.Messages;
        if (msgs.Count == 0)
        {
            OpenCodeMessagesPanel.Children.Add(new TextBlock
            {
                Text = _openCode.IsConnected ? L.T("Нет сообщений. Введите задачу ниже…") : L.T("OpenCode не подключён"),
                FontSize = 12,
                Foreground = (Brush)FindResource("Fg2"),
                Margin = new Thickness(4),
            });
            return;
        }

        foreach (OpenCodeMessage m in msgs)
        {
            if (m.IsActivity)
            {
                OpenCodeMessagesPanel.Children.Add(new TextBlock
                {
                    Text = m.DisplayText,
                    FontSize = 11,
                    Foreground = (Brush)FindResource("Fg3"),
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(4, 2, 4, 2),
                });
                continue;
            }

            bool isUser = m.Role == "user";
            var box = new Border
            {
                Background = (Brush)FindResource(isUser ? "ChipBg" : "TileBg"),
                BorderBrush = (Brush)FindResource("TileStroke"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(10, 7, 10, 7),
                Margin = new Thickness(isUser ? 36 : 0, 3, isUser ? 0 : 12, 3),
                HorizontalAlignment = isUser ? HorizontalAlignment.Right : HorizontalAlignment.Stretch,
            };
            var stack = new StackPanel();
            stack.Children.Add(new TextBlock
            {
                Text = m.Label,
                FontSize = 10.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = (Brush)FindResource(isUser ? "AccentBlue" : "Accent"),
            });
            stack.Children.Add(new TextBlock
            {
                Text = m.DisplayText,
                FontSize = 12.5,
                Foreground = (Brush)FindResource("Fg"),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 2, 0, 0),
            });
            box.Child = stack;
            OpenCodeMessagesPanel.Children.Add(box);
        }
        OpenCodeAnswerScroll.ScrollToEnd();
    }

    private void RenderSessionOverlay()
    {
        if (_openCode == null) return;
        IReadOnlyList<OpenCodeSessionInfo> all = SessionList.Order(_openCode.Sessions);
        bool searchable = all.Count >= SessionList.SearchThreshold;
        OpenCodeSessionSearch.Visibility = searchable ? Visibility.Visible : Visibility.Collapsed;

        IReadOnlyList<OpenCodeSessionInfo> filtered = SessionList.Filter(all, _sessionFilter);
        OpenCodeSessionListPanel.Children.Clear();
        foreach (OpenCodeSessionInfo s in filtered)
        {
            bool current = s.Id == _openCode.SelectedSessionId;
            var btn = new Button
            {
                Style = (Style)FindResource("Pill"),
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Stretch,
                Margin = new Thickness(0, 2, 0, 2),
                Padding = new Thickness(12, 8, 12, 8),
            };
            var row = new DockPanel();
            var dot = new System.Windows.Shapes.Ellipse
            {
                Width = 7,
                Height = 7,
                Fill = (Brush)FindResource(s.IsRunning ? "Warm" : current ? "AccentBlue" : "Fg3"),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 8, 0),
            };
            DockPanel.SetDock(dot, Dock.Left);
            row.Children.Add(dot);

            string folder = SessionList.FolderName(s.Directory);
            string when = SessionList.RelativeTime(s.UpdatedAt, DateTime.UtcNow);
            var right = new TextBlock
            {
                Text = string.IsNullOrEmpty(folder) ? when : $"{folder} · {when}",
                FontSize = 11,
                Foreground = (Brush)FindResource("Fg2"),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(8, 0, 0, 0),
            };
            DockPanel.SetDock(right, Dock.Right);
            row.Children.Add(right);

            row.Children.Add(new TextBlock
            {
                Text = string.IsNullOrWhiteSpace(s.Title) ? L.T("Без названия") : s.Title,
                FontSize = 12.5,
                FontWeight = current ? FontWeights.SemiBold : FontWeights.Normal,
                TextTrimming = TextTrimming.CharacterEllipsis,
            });
            btn.Content = row;
            string sid = s.Id;
            btn.Click += (_, _) =>
            {
                _openCode?.SelectSession(sid);
                OpenCodeSessionOverlay.Visibility = Visibility.Collapsed;
                OpenCodeMainView.Visibility = Visibility.Visible;
                RefreshOpenCodeUi();
            };
            OpenCodeSessionListPanel.Children.Add(btn);
        }
    }

    private void RenderDiffOverlay()
    {
        if (_openCode == null) return;
        long rev = _openCode.DiffsRevision;
        if (rev == _renderedDiffRevision && !_openCode.IsDiffLoading && OpenCodeDiffListPanel.Children.Count > 0) return;
        _renderedDiffRevision = rev;
        OpenCodeDiffListPanel.Children.Clear();

        if (_openCode.IsDiffLoading)
        {
            OpenCodeDiffListPanel.Children.Add(new TextBlock { Text = L.T("Загружаю изменения…"), Foreground = (Brush)FindResource("Fg2") });
            return;
        }
        if (!string.IsNullOrWhiteSpace(_openCode.DiffError))
        {
            OpenCodeDiffListPanel.Children.Add(new TextBlock { Text = _openCode.DiffError, Foreground = (Brush)FindResource("Danger") });
            return;
        }

        IReadOnlyList<OpenCodeFileDiff> diffs = _openCode.Diffs;
        if (diffs.Count == 0)
        {
            OpenCodeDiffListPanel.Children.Add(new TextBlock { Text = L.T("В этой сессии пока нет изменений"), Foreground = (Brush)FindResource("Fg2") });
            return;
        }

        foreach (OpenCodeFileDiff d in diffs)
        {
            var card = new Border
            {
                Background = (Brush)FindResource("ChipBg"),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(10, 7, 10, 7),
                Margin = new Thickness(0, 3, 0, 3),
                Cursor = Cursors.Hand,
            };
            var stack = new StackPanel();
            var head = new DockPanel();
            var stats = new TextBlock { Text = d.Stats, FontSize = 11.5, Foreground = (Brush)FindResource("Accent"), Margin = new Thickness(8, 0, 0, 0) };
            DockPanel.SetDock(stats, Dock.Right);
            head.Children.Add(stats);
            head.Children.Add(new TextBlock { Text = $"{d.Name} ({d.StatusLabel})", FontSize = 12.5, FontWeight = FontWeights.SemiBold });
            stack.Children.Add(head);

            if (_expandedDiffFile == d.File)
            {
                foreach (OpenCodeDiffLine line in OpenCodeService.SplitPatch(d.Patch))
                {
                    Brush fg = line.Kind switch
                    {
                        "added" => (Brush)FindResource("Accent"),
                        "removed" => (Brush)FindResource("Danger"),
                        "hunk" => (Brush)FindResource("AccentBlue"),
                        _ => (Brush)FindResource("Fg2"),
                    };
                    stack.Children.Add(new TextBlock
                    {
                        Text = line.Text,
                        FontFamily = new FontFamily("Cascadia Mono, Consolas"),
                        FontSize = 11,
                        Foreground = fg,
                    });
                }
            }
            card.Child = stack;
            string path = d.File;
            card.MouseLeftButtonUp += (_, _) =>
            {
                _expandedDiffFile = _expandedDiffFile == path ? null : path;
                _renderedDiffRevision = -1;
                RenderDiffOverlay();
            };
            OpenCodeDiffListPanel.Children.Add(card);
        }
    }

    private void OpenCodeSessions_Click(object sender, RoutedEventArgs e)
    {
        OpenCodeMainView.Visibility = Visibility.Collapsed;
        OpenCodeDiffOverlay.Visibility = Visibility.Collapsed;
        OpenCodeSessionOverlay.Visibility = Visibility.Visible;
        RenderSessionOverlay();
    }

    private void OpenCodeCloseOverlay_Click(object sender, RoutedEventArgs e)
    {
        OpenCodeSessionOverlay.Visibility = Visibility.Collapsed;
        OpenCodeDiffOverlay.Visibility = Visibility.Collapsed;
        OpenCodeMainView.Visibility = Visibility.Visible;
    }

    private void OpenCodeSessionSearch_TextChanged(object sender, TextChangedEventArgs e)
    {
        _sessionFilter = OpenCodeSessionSearch.Text;
        RenderSessionOverlay();
    }

    private async void OpenCodeDiff_Click(object sender, RoutedEventArgs e)
    {
        if (_openCode == null) return;
        OpenCodeMainView.Visibility = Visibility.Collapsed;
        OpenCodeSessionOverlay.Visibility = Visibility.Collapsed;
        OpenCodeDiffOverlay.Visibility = Visibility.Visible;
        _renderedDiffRevision = -1;
        RenderDiffOverlay();
        await _openCode.RefreshDiffAsync();
        RenderDiffOverlay();
    }

    private async void OpenCodeNewSession_Click(object sender, RoutedEventArgs e)
    {
        if (_openCode != null) await _openCode.CreateSessionAsync();
        RefreshOpenCodeUi();
    }

    private async void OpenCodeDeleteSession_Click(object sender, RoutedEventArgs e)
    {
        if (_openCode?.SelectedSessionId is not string sid) return;
        if (!_confirmDeleteSession)
        {
            _confirmDeleteSession = true;
            OpenCodeDeleteSessionBtn.Content = L.T("Удалить?");
            return;
        }
        _confirmDeleteSession = false;
        OpenCodeDeleteSessionBtn.Content = "×";
        await _openCode.DeleteSessionAsync(sid);
        RefreshOpenCodeUi();
    }

    private async void OpenCodeModelPrev_Click(object sender, RoutedEventArgs e)
    {
        if (_openCode != null) await _openCode.CycleModelAsync(-1);
        RefreshOpenCodeUi();
    }

    private async void OpenCodeModelNext_Click(object sender, RoutedEventArgs e)
    {
        if (_openCode != null) await _openCode.CycleModelAsync(1);
        RefreshOpenCodeUi();
    }

    private async void OpenCodeSend_Click(object sender, RoutedEventArgs e) => await SendOpenCodePromptAsync();

    private async void OpenCodeInput_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && (Keyboard.Modifiers & ModifierKeys.Shift) == 0)
        {
            e.Handled = true;
            await SendOpenCodePromptAsync();
        }
    }

    private async Task SendOpenCodePromptAsync()
    {
        if (_openCode == null) return;
        string text = OpenCodeInput.Text.Trim();
        if (text.Length == 0) return;
        OpenCodeInput.Text = "";
        await _openCode.SendPromptAsync(text);
        RefreshOpenCodeUi();
    }

    private async void OpenCodeStop_Click(object sender, RoutedEventArgs e)
    {
        if (_openCode != null) await _openCode.InterruptAsync();
        RefreshOpenCodeUi();
    }

    private async void OpenCodeAllow_Click(object sender, RoutedEventArgs e)
    {
        if (_openCode != null) await _openCode.ReplyPermissionAsync("once");
        RefreshOpenCodeUi();
    }

    private async void OpenCodeDeny_Click(object sender, RoutedEventArgs e)
    {
        if (_openCode != null) await _openCode.ReplyPermissionAsync("reject");
        RefreshOpenCodeUi();
    }

    private async void OpenCodeOlder_Click(object sender, RoutedEventArgs e)
    {
        if (_openCode != null) await _openCode.LoadOlderMessagesAsync();
        RefreshOpenCodeUi();
    }

    private void OpenCodeLaunchApp_Click(object sender, RoutedEventArgs e) => _openCode?.OpenApp();
}
