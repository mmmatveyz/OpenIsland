using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using DynamicIsland.Services;
using OpenIsland;

namespace DynamicIsland;

/// <summary>Dev Processes &amp; Listening Ports widget inside SystemPage (polled only while SystemPage is visible).</summary>
public partial class MainWindow
{
    private DevProcessService? _devProcesses;
    private int? _killTargetPid;
    private string _killTargetName = "";

    private void InitProcesses()
    {
        _devProcesses = new DevProcessService(Dispatcher);
        _devProcesses.Changed += RenderProcesses;
        SystemPage.IsVisibleChanged += (_, _) => UpdateProcessesActive();
    }

    private void ShutdownProcesses()
    {
        try { _devProcesses?.Dispose(); } catch { }
        _devProcesses = null;
    }

    private void UpdateProcessesActive()
    {
        bool active = _mode == Mode.Expanded && TabSystem.IsChecked == true && SystemPage.IsVisible;
        _devProcesses?.SetActive(active);
    }

    private void ProcMode_Checked(object sender, RoutedEventArgs e) => RenderProcesses();

    private void RenderProcesses()
    {
        if (_devProcesses == null || ProcessesListPanel == null) return;

        bool all = ProcModeAll.IsChecked == true;
        IReadOnlyList<DevProcessInfo> visible = all
            ? _devProcesses.Items
            : _devProcesses.Items.Where(p => DevProcesses.IsKnown(p.Name)).ToList();
        ProcSummaryText.Text = !_devProcesses.HasSample
            ? L.T("сканирую…")
            : visible.Count == 0
                ? L.T("нет активных")
                : $"{visible.Count}";

        ProcessesListPanel.Children.Clear();
        foreach (DevProcessInfo p in visible.Take(25))
        {
            var btn = new Button
            {
                Style = (Style)FindResource("Pill"),
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Stretch,
                Margin = new Thickness(0, 2, 0, 2),
                Padding = new Thickness(10, 6, 10, 6),
            };
            var row = new DockPanel();
            string ports = p.Ports.Count > 0 ? DevProcesses.FormatPorts(p.Ports) : "";
            var right = new TextBlock
            {
                Text = $"{DevProcesses.FormatMemory(p.WorkingSetBytes)} · PID {p.Pid}{(ports.Length > 0 ? " · :" + ports : "")}",
                FontSize = 11,
                Foreground = (Brush)FindResource("Fg2"),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(8, 0, 0, 0),
            };
            DockPanel.SetDock(right, Dock.Right);
            row.Children.Add(right);

            row.Children.Add(new TextBlock
            {
                Text = DevProcesses.Normalize(p.Name),
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                TextTrimming = TextTrimming.CharacterEllipsis,
            });
            btn.Content = row;
            int pid = p.Pid;
            string name = p.Name;
            btn.Click += (_, _) =>
            {
                _killTargetPid = pid;
                _killTargetName = name;
                ProcKillLabel.Text = L.F("Завершить {0} (PID {1})?", name, pid);
                ProcKillBar.Visibility = Visibility.Visible;
                Remeasure();
            };
            ProcessesListPanel.Children.Add(btn);
        }
    }

    private void ProcKillCancel_Click(object sender, RoutedEventArgs e)
    {
        _killTargetPid = null;
        ProcKillBar.Visibility = Visibility.Collapsed;
        Remeasure();
    }

    private void ProcKillConfirm_Click(object sender, RoutedEventArgs e)
    {
        if (_killTargetPid is not int pid) return;
        try
        {
            using Process proc = Process.GetProcessById(pid);
            proc.Kill(entireProcessTree: true);
        }
        catch (Exception ex)
        {
            Log.Write($"processes: failed to kill {pid} ({_killTargetName}): {ex.Message}");
        }
        _killTargetPid = null;
        ProcKillBar.Visibility = Visibility.Collapsed;
        _devProcesses?.Refresh();
        Remeasure();
    }
}
