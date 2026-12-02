using Avalonia;
using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Media;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using Mesen.Config;
using Mesen.Debugger.Controls;
using Mesen.Debugger.Disassembly;
using Mesen.Debugger.Utilities;
using Mesen.Debugger.Windows;
using Mesen.Interop;
using Mesen.Localization;
using Mesen.Utilities;
using Mesen.ViewModels;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Mesen.Debugger.ViewModels
{
	public partial class TraceLoggerViewModel : DisposableViewModel, ISelectableModel
	{
		public TraceLoggerConfig Config { get; }
		[ObservableProperty] public partial TraceLoggerStyleProvider StyleProvider { get; set; }
		[ObservableProperty] public partial CodeLineData[] TraceLogLines { get; set; } = Array.Empty<CodeLineData>();
		[ObservableProperty] public partial int VisibleRowCount { get; set; } = 100;
		[ObservableProperty] public partial int ScrollPosition { get; set; } = 0;
		[ObservableProperty] public partial int MinScrollPosition { get; set; } = 0;
		[ObservableProperty] public partial int MaxScrollPosition { get; set; } = DebugApi.TraceLogBufferSize;
		[ObservableProperty] public partial bool IsLoggingToFile { get; set; } = false;

		[ObservableProperty] public partial List<TraceLoggerOptionTab> Tabs { get; set; } = new();
		[ObservableProperty] public partial TraceLoggerOptionTab SelectedTab { get; set; } = null!;

		[ObservableProperty] public partial string? TraceFile { get; set; } = null;
		[ObservableProperty] public partial bool AllowOpenTraceFile { get; private set; } = false;
		[ObservableProperty] public partial bool IsStartLoggingEnabled { get; set; }

		[ObservableProperty] public partial bool ShowByteCode { get; private set; }

		[ObservableProperty] public partial int SelectionStart { get; private set; }
		[ObservableProperty] public partial int SelectionEnd { get; private set; }
		[ObservableProperty] public partial int SelectionAnchor { get; private set; }
		[ObservableProperty] public partial int SelectedRow { get; private set; }

		[ObservableProperty] public partial List<ContextMenuAction> ToolbarItems { get; private set; } = new();

		[ObservableProperty] public partial List<ContextMenuAction> FileMenuItems { get; private set; } = new();
		[ObservableProperty] public partial List<ContextMenuAction> DebugMenuItems { get; private set; } = new();
		[ObservableProperty] public partial List<ContextMenuAction> SearchMenuItems { get; private set; } = new();
		[ObservableProperty] public partial List<ContextMenuAction> ViewMenuItems { get; private set; } = new();

		public QuickSearchViewModel QuickSearch { get; } = new();

		private DisassemblyViewer? _viewer = null;

		public TraceLoggerViewModel()
		{
			Config = ConfigManager.Config.Debug.TraceLogger;
			StyleProvider = new TraceLoggerStyleProvider(this);

			if(Design.IsDesignMode) {
				Tabs = new() { new TraceLoggerOptionTab(this, CpuType.Nes, Config.NesConfig, true) };
				SelectedTab = Tabs[0];
				return;
			}

			QuickSearch.OnFind += QuickSearch_OnFind;

			AddDisposable(QuickSearch.ObserveProp(nameof(QuickSearch.IsSearchBoxVisible), () => {
				if(!QuickSearch.IsSearchBoxVisible) {
					_viewer?.Focus();
				}
			}));

			UpdateAvailableTabs();

			AddDisposable(this.ObserveProp(nameof(ScrollPosition), () => {
				UpdateScrollPosition();
				UpdateLog();
			}));
			AddDisposable(this.ObserveProp(nameof(MinScrollPosition), UpdateScrollPosition));
			AddDisposable(this.ObserveProp(nameof(MaxScrollPosition), UpdateScrollPosition));

			AddDisposable(this.ObserveProp(nameof(IsLoggingToFile), () => {
				AllowOpenTraceFile = !IsLoggingToFile && TraceFile != null;
			}));

			AddDisposable(this.ObserveProp([nameof(SelectionStart), nameof(SelectionEnd), nameof(SelectedRow), nameof(SelectionAnchor)], () => {
				SelectionStart = Math.Max(MinScrollPosition, Math.Min(DebugApi.TraceLogBufferSize - 1, SelectionStart));
				SelectionEnd = Math.Max(MinScrollPosition, Math.Min(DebugApi.TraceLogBufferSize - 1, SelectionEnd));
				SelectedRow = Math.Max(MinScrollPosition, Math.Min(DebugApi.TraceLogBufferSize - 1, SelectedRow));
				SelectionAnchor = Math.Max(MinScrollPosition, Math.Min(DebugApi.TraceLogBufferSize - 1, SelectionAnchor));
			}));
		}

		private void UpdateScrollPosition()
		{
			ScrollPosition = Math.Max(MinScrollPosition, Math.Min(ScrollPosition, MaxScrollPosition));
		}

		public void SetViewer(DisassemblyViewer viewer)
		{
			_viewer = viewer;
		}

		private void QuickSearch_OnFind(OnFindEventArgs e)
		{
			CodeLineData[] lines = GetCodeLines(0, DebugApi.TraceLogBufferSize);
			string needle = e.SearchString.ToLowerInvariant();

			int startRow = SelectedRow;
			if(e.Direction == SearchDirection.Backward) {
				startRow--;
			} else if(e.SkipCurrent) {
				startRow++;
			}
			int sign = e.Direction == SearchDirection.Backward ? -1 : 1;

			for(int i = 0; i < lines.Length; i++) {
				int lineIndex = (i * sign + startRow) % lines.Length;
				if(lineIndex < 0) {
					lineIndex += lines.Length;
				}
				if(lines[lineIndex].Text.Contains(needle, StringComparison.OrdinalIgnoreCase)) {
					Dispatcher.UIThread.Post(() => {
						ScrollToRowNumber(lineIndex);
						SelectedRow = lineIndex;
						SelectionStart = lineIndex;
						SelectionEnd = lineIndex;
						InvalidateVisual();
					});
					e.Success = true;
					return;
				}
			}
			e.Success = false;
		}

		public void InitializeMenu(Window wnd)
		{
			FileMenuItems = AddDisposables(new List<ContextMenuAction>() {
				new ContextMenuAction() {
					ActionType = ActionType.Exit,
					OnClick = () => wnd.Close()
				}
			});

			DebugMenuItems.AddRange(AddDisposables(DebugSharedActions.GetStepActions(wnd, () => MainWindowViewModel.Instance.RomInfo.ConsoleType.GetMainCpuType())));
			ToolbarItems.AddRange(AddDisposables(DebugSharedActions.GetStepActions(wnd, () => MainWindowViewModel.Instance.RomInfo.ConsoleType.GetMainCpuType())));

			ViewMenuItems = AddDisposables(new List<ContextMenuAction>() {
				new ContextMenuAction() {
					ActionType = ActionType.Refresh,
					Shortcut = () => ConfigManager.Config.Debug.Shortcuts.Get(DebuggerShortcut.Refresh),
					OnClick = () => UpdateLog()
				},
				new ContextMenuSeparator(),
				new ContextMenuAction() {
					ActionType = ActionType.EnableAutoRefresh,
					IsSelected = () => Config.AutoRefresh,
					OnClick = () => Config.AutoRefresh = !Config.AutoRefresh
				},
				new ContextMenuAction() {
					ActionType = ActionType.RefreshOnBreakPause,
					IsSelected = () => Config.RefreshOnBreakPause,
					OnClick = () => Config.RefreshOnBreakPause = !Config.RefreshOnBreakPause
				},
				new ContextMenuSeparator(),
				new ContextMenuAction() {
					ActionType = ActionType.ShowToolbar,
					IsSelected = () => Config.ShowToolbar,
					OnClick = () => Config.ShowToolbar = !Config.ShowToolbar
				}
			});

			SearchMenuItems = AddDisposables(new List<ContextMenuAction>() {
				new ContextMenuAction() {
					ActionType = ActionType.Find,
					Shortcut = () => ConfigManager.Config.Debug.Shortcuts.Get(DebuggerShortcut.Find),
					OnClick = () => QuickSearch.Open()
				},
				new ContextMenuAction() {
					ActionType = ActionType.FindPrev,
					Shortcut = () => ConfigManager.Config.Debug.Shortcuts.Get(DebuggerShortcut.FindPrev),
					OnClick = () => QuickSearch.FindPrev()
				},
				new ContextMenuAction() {
					ActionType = ActionType.FindNext,
					Shortcut = () => ConfigManager.Config.Debug.Shortcuts.Get(DebuggerShortcut.FindNext),
					OnClick = () => QuickSearch.FindNext()
				},
			});

			DebugShortcutManager.RegisterActions(wnd, FileMenuItems);
			DebugShortcutManager.RegisterActions(wnd, DebugMenuItems);
			DebugShortcutManager.RegisterActions(wnd, ViewMenuItems);
			DebugShortcutManager.RegisterActions(wnd, SearchMenuItems);
		}

		public void InvalidateVisual()
		{
			TraceLogLines = (CodeLineData[])TraceLogLines.Clone();
		}

		public void UpdateAvailableTabs()
		{
			foreach(TraceLoggerOptionTab tab in Tabs) {
				tab.Dispose();
			}

			List<TraceLoggerOptionTab> tabs = new();
			RomInfo romInfo = EmuApi.GetRomInfo();
			bool showEnableButton = romInfo.CpuTypes.Count > 1;
			StyleProvider.SetConsoleType(romInfo.ConsoleType);
			foreach(CpuType type in romInfo.CpuTypes) {
				tabs.Add(AddDisposable(new TraceLoggerOptionTab(this, type, Config.NesConfig, showEnableButton)));
			}

			Tabs = tabs;
			SelectedTab = tabs[0];

			UpdateOptions();
		}

		public void UpdateOptions()
		{
			bool forceEnable = Tabs.Count == 1;
			bool isStartLoggingEnabled = forceEnable;
			bool showByteCode = false;

			RomInfo romInfo = EmuApi.GetRomInfo();
			foreach(CpuType cpuType in romInfo.CpuTypes) {
				showByteCode |= Config.NesConfig.ShowByteCode;
				isStartLoggingEnabled |= Config.NesConfig.Enabled;
			}

			UpdateCoreOptions();

			IsStartLoggingEnabled = isStartLoggingEnabled;
			ShowByteCode = showByteCode;
			UpdateLog();
		}

		public void UpdateCoreOptions()
		{
			RomInfo romInfo = EmuApi.GetRomInfo();
			foreach(CpuType cpuType in romInfo.CpuTypes) {
				TraceLoggerCpuConfig cfg = Config.NesConfig;
				InteropTraceLoggerOptions options = new InteropTraceLoggerOptions() {
					Enabled = romInfo.CpuTypes.Count == 1 || cfg.Enabled,
					UseLabels = cfg.UseLabels,
					IndentCode = cfg.IndentCode,
					Format = Encoding.UTF8.GetBytes(cfg.UseCustomFormat ? cfg.Format : TraceLoggerOptionTab.GetAutoFormat(cfg)),
					Condition = Encoding.UTF8.GetBytes(cfg.Condition)
				};

				Array.Resize(ref options.Condition, 1000);
				Array.Resize(ref options.Format, 1000);

				DebugApi.SetTraceOptions(cpuType, options);
			}
		}

		public void UpdateLog(bool scrollToBottom = false)
		{
			int traceSize = (int)DebugApi.GetExecutionTraceSize();
			CodeLineData[] lines = GetCodeLines(ScrollPosition, VisibleRowCount);

			Dispatcher.UIThread.Post(() => {
				MinScrollPosition = Math.Min(MaxScrollPosition, DebugApi.TraceLogBufferSize - traceSize);
				TraceLogLines = lines;

				if(scrollToBottom) {
					ScrollToBottom(false);
				}
			});
		}

		public void SetSelectedRow(int rowNumber)
		{
			rowNumber += ScrollPosition;
			SelectionStart = rowNumber;
			SelectionEnd = rowNumber;
			SelectedRow = rowNumber;
			SelectionAnchor = rowNumber;
			InvalidateVisual();
		}

		public bool IsSelected(int rowNumber)
		{
			rowNumber += ScrollPosition;
			return rowNumber >= SelectionStart && rowNumber <= SelectionEnd;
		}

		public void MoveCursor(int rowOffset, bool extendSelection)
		{
			int rowNumber = SelectedRow + rowOffset - ScrollPosition;
			if(extendSelection) {
				ResizeSelectionTo(rowNumber);
			} else {
				SetSelectedRow(rowNumber);
				ScrollToRowNumber(rowNumber + ScrollPosition, rowOffset < 0 ? ScrollDisplayPosition.Top : ScrollDisplayPosition.Bottom);
			}
		}

		public void ResizeSelectionTo(int rowNumber)
		{
			rowNumber += ScrollPosition;

			if(SelectedRow == rowNumber) {
				return;
			}

			bool anchorTop = SelectionAnchor == SelectionStart;
			if(anchorTop) {
				if(rowNumber < SelectionStart) {
					SelectionEnd = SelectionStart;
					SelectionStart = rowNumber;
				} else {
					SelectionEnd = rowNumber;
				}
			} else {
				if(rowNumber < SelectionEnd) {
					SelectionStart = rowNumber;
				} else {
					SelectionStart = SelectionEnd;
					SelectionEnd = rowNumber;
				}
			}

			ScrollDisplayPosition displayPos = SelectedRow < rowNumber ? ScrollDisplayPosition.Bottom : ScrollDisplayPosition.Top;
			SelectedRow = rowNumber;
			ScrollToRowNumber(rowNumber, displayPos);

			InvalidateVisual();
		}

		public void Scroll(int offset)
		{
			ScrollPosition += offset;
		}

		public void ScrollToTop(bool extendSelection)
		{
			if(extendSelection) {
				ResizeSelectionTo(-ScrollPosition);
			} else {
				ScrollPosition = 0;
				SetSelectedRow(0);
			}
		}

		public void ScrollToBottom(bool extendSelection)
		{
			if(extendSelection) {
				ResizeSelectionTo(DebugApi.TraceLogBufferSize - 1 - ScrollPosition);
			} else {
				ScrollPosition = MaxScrollPosition;
				SetSelectedRow(DebugApi.TraceLogBufferSize - 1);
			}
		}

		public void SelectAll()
		{
			SelectionStart = 0;
			SelectionEnd = DebugApi.TraceLogBufferSize - 1;
			InvalidateVisual();
		}

		public void CopySelection()
		{
			StringBuilder sb = new();

			int len = SelectionEnd - SelectionStart + 1;
			CodeLineData[] lines = GetCodeLines(SelectionStart, len);

			for(int i = 0; i < len; i++) {
				string addrFormat = "X" + lines[i].CpuType.GetAddressSize();
				sb.AppendLine(lines[i].GetAddressText(AddressDisplayType.CpuAddress, addrFormat).PadRight(6) + " " + lines[i].Text);
			}
			ApplicationHelper.GetMainWindow()?.Clipboard?.SetTextAsync(sb.ToString());
		}

		private bool IsRowVisible(int rowNumber)
		{
			return rowNumber > ScrollPosition && rowNumber < ScrollPosition + VisibleRowCount;
		}

		private void ScrollToRowNumber(int rowNumber, ScrollDisplayPosition position = ScrollDisplayPosition.Center)
		{
			if(IsRowVisible(rowNumber)) {
				//Row is already visible, don't scroll
				return;
			}

			switch(position) {
				case ScrollDisplayPosition.Top: ScrollPosition = rowNumber; break;
				case ScrollDisplayPosition.Center: ScrollPosition = rowNumber - (VisibleRowCount / 2) + 1; break;
				case ScrollDisplayPosition.Bottom: ScrollPosition = rowNumber - VisibleRowCount + 1; break;
			}
		}

		private CodeLineData[] GetCodeLines(int startIndex, int rowCount)
		{
			TraceRow[] rows = DebugApi.GetExecutionTrace((uint)(DebugApi.TraceLogBufferSize - startIndex - rowCount), (uint)rowCount);

			List<CodeLineData> lines = new(rowCount);

			CodeLineData emptyLine = new CodeLineData(CpuType.Nes);
			int emptyLineCount = rowCount - rows.Length;
			for(int i = 0; i < emptyLineCount; i++) {
				lines.Add(emptyLine);
			}

			for(int i = rows.Length - 1; i >= 0; i--) {
				lines.Add(new CodeLineData(rows[i].Type) {
					Address = (int)rows[i].ProgramCounter,
					AbsoluteAddress = new() { Address = -1 },
					Text = rows[i].GetOutput(),
					OpSize = rows[i].ByteCodeSize,
					ByteCode = rows[i].GetByteCode()
				});
			}

			return lines.ToArray();
		}

		public AddressInfo? GetSelectedRowAddress()
		{
			TraceRow[] rows = DebugApi.GetExecutionTrace(DebugApi.TraceLogBufferSize - (uint)SelectedRow - 1, 1);
			if(rows.Length > 0) {
				return new AddressInfo() {
					Address = (int)rows[0].ProgramCounter,
					Type = rows[0].Type.ToMemoryType()
				};
			}

			return null;
		}
	}

	public partial class TraceLoggerOptionTab : DisposableViewModel
	{
		public string TabName { get; set; } = "";
		public Control HelpTooltip => ExpressionTooltipHelper.GetHelpTooltip(CpuType, false);
		public Control FormatTooltip => GetFormatTooltip();

		public CpuType CpuType { get; set; } = CpuType.Nes;

		public string LogOptionsTitle { get; }
		public bool ShowEnableButton { get; }

		public TraceLoggerCpuConfig Options { get; }

		[ObservableProperty] public partial string Format { get; set; } = "";
		[ObservableProperty] public partial bool IsConditionValid { get; set; } = true;

		private TraceLoggerViewModel _traceLogger;

		public TraceLoggerOptionTab(TraceLoggerViewModel traceLogger, CpuType cpuType, TraceLoggerCpuConfig options, bool showEnableButton)
		{
			_traceLogger = traceLogger;
			CpuType = cpuType;
			Options = options;

			ShowEnableButton = showEnableButton;

			AddDisposable(ReactiveHelper.RegisterRecursiveObserver(options, OnOptionsChanged));
			UpdateFormat();

			if(string.IsNullOrWhiteSpace(Options.Format)) {
				//Set custom format to the default if it's empty
				Options.Format = GetAutoFormat(Options);
			}

			TabName = ResourceHelper.GetEnumText(cpuType);
			LogOptionsTitle = string.Format(ResourceHelper.GetViewLabel(nameof(TraceLoggerWindow), "grpLogOptions"), ResourceHelper.GetEnumText(cpuType));
		}

		private void OnOptionsChanged(object? sender, PropertyChangedEventArgs e)
		{
			UpdateFormat();

			if(e.PropertyName == nameof(TraceLoggerCpuConfig.UseCustomFormat) && Options.UseCustomFormat && string.IsNullOrWhiteSpace(Options.Format)) {
				//Set custom format to the default if it's empty
				Options.Format = Format;
			}

			if(Options.Enabled) {
				//Auto-select current tab when enabled
				_traceLogger.SelectedTab = this;
			}

			if(!string.IsNullOrWhiteSpace(Options.Condition)) {
				DebugApi.EvaluateExpression(Options.Condition, CpuType, out EvalResultType result, false);
				IsConditionValid = result == EvalResultType.Numeric || result == EvalResultType.Boolean;
			} else {
				IsConditionValid = true;
			}

			_traceLogger.UpdateOptions();
		}

		private void UpdateFormat()
		{
			if(!Options.UseCustomFormat) {
				Format = GetAutoFormat(Options);
			}
		}

		public static string GetAutoFormat(TraceLoggerCpuConfig cfg)
		{
			string format = "";
			int alignValue = 24;

			void addTag(bool condition, string formatText, int align = 0)
			{
				if(condition) {
					format += formatText;
					alignValue += align;
				}
			}

			format += "[Disassembly]";
			addTag(cfg.ShowEffectiveAddresses, "[EffectiveAddress]", 8);
			addTag(cfg.ShowMemoryValues, " [MemoryValue,h]", 6);
			format += "[Align," + alignValue.ToString() + "] ";

			addTag(cfg.ShowRegisters, "A:[A,2h] X:[X,2h] Y:[Y,2h] S:[SP,2h] ");
			addTag(cfg.ShowStatusFlags, cfg.StatusFormat switch {
				StatusFlagFormat.Hexadecimal => "P:[P,h] ",
				StatusFlagFormat.CompactText => "P:[P] ",
				StatusFlagFormat.Text or _ => "P:[P,8] "
			});

			addTag(cfg.ShowFramePosition, "V:[Scanline,3] H:[Cycle,3] ");
			addTag(cfg.ShowFrameCounter, "Fr:[FrameCount] ");
			addTag(cfg.ShowClockCounter, "Cycle:[CycleCount] ");
			addTag(cfg.ShowByteCode, "BC:[ByteCode]");

			return format.Trim();
		}

		private Control GetFormatTooltip()
		{
			StackPanel panel = new();

			void addRow(string text) { panel.Children.Add(new TextBlock() { Text = text }); }
			void addBoldRow(string text) { panel.Children.Add(new TextBlock() { Text = text, FontWeight = Avalonia.Media.FontWeight.Bold }); }

			addBoldRow("Notes");
			addRow("You can customize the output by enabling the 'Use custom format' option and manually editing the format.");
			addRow(" ");
			addRow("Tags can have their display format configured by using a comma and specifying the format options. e.g:");
			addRow("  [Scanline,3] - display scanline in decimal, pad to always be 3 characters wide");
			addRow("  [Scanline,h] - display scanline in hexadecimal");
			addRow("  [Scanline,3h] - display scanline in decimal, pad to always be 3 characters wide");
			addRow(" ");
			addBoldRow("Common tags");
			addRow("  [ByteCode] - byte code for the instruction (1 to 3 bytes)");
			addRow("  [Disassembly] - disassembly for the current instruction");
			addRow("  [EffectiveAddress] - effective address used for indirect addressing modes");
			addRow("  [MemoryValue] - value stored at the memory location referred to by the instruction");
			addRow("  [PC] - program counter");
			addRow("  [Cycle] - current horizontal cycle (H)");
			addRow("  [HClock] - current horizontal cycle (H, in master clocks)");
			addRow("  [Scanline] - current scanline (V)");
			addRow("  [FrameCount] - current frame number");
			addRow("  [CycleCount] - current CPU cycle (64-bit unsigned value)");
			addRow("  [Align,X] - add spaces to ensure the line is X characters long");
			addRow(" ");

			addBoldRow("CPU-specific tags (" + ResourceHelper.GetEnumText(CpuType) + ")");

			string[] tokens = { "A", "P", "SP", "X", "Y" };

			Grid tokenGrid = new Grid() {
				ColumnDefinitions = new("40, 40, 40, 40"),
				RowDefinitions = new(string.Join(",", Enumerable.Repeat("Auto", (tokens.Length / 4) + 1))),
				Margin = new Thickness(5, 0, 0, 0)
			};

			int col = 0;
			int row = 0;
			foreach(string token in tokens) {
				TextBlock txt = new() { Text = $"[{token}]", Padding = new Thickness(0, 0, 5, 0) };
				tokenGrid.Children.Add(txt);
				Grid.SetColumn(txt, col);
				Grid.SetRow(txt, row);
				col++;
				if(col == 4) {
					col = 0;
					row++;
				}
			}

			panel.Children.Add(tokenGrid);

			return panel;
		}
	}

	public class TraceLoggerStyleProvider : ILineStyleProvider
	{
		private TraceLoggerViewModel _model;

		public TraceLoggerStyleProvider(TraceLoggerViewModel model)
		{
			_model = model;
		}

		public int AddressSize { get; private set; } = 6;
		public int ByteCodeStringLength { get; private set; } = 4;

		public List<CodeColor> GetCodeColors(CodeLineData lineData, bool highlightCode, string addressFormat, Color? textColor, bool showMemoryValues)
		{
			return CodeHighlighting.GetCpuHighlights(lineData, highlightCode, addressFormat, textColor, showMemoryValues);
		}

		public LineProperties GetLineStyle(CodeLineData lineData, int lineIndex)
		{
			LineProperties props = new();

			if(_model != null && lineData.HasAddress) {
				int lineNumber = _model.ScrollPosition + lineIndex;
				props.IsSelectedRow = lineNumber >= _model.SelectionStart && lineNumber <= _model.SelectionEnd;
				props.IsActiveRow = _model.SelectedRow == lineNumber;
			}

			return props;
		}

		internal void SetConsoleType(ConsoleType consoleType)
		{
			AddressSize = consoleType.GetMainCpuType().GetAddressSize();
			ByteCodeStringLength = consoleType.GetMainCpuType().GetByteCodeStringLength();
		}
	}
}
