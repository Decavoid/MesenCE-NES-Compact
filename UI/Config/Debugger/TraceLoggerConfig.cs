using Avalonia;
using Avalonia.Media;
using Mesen.Debugger;
using Mesen.Interop;
using Mesen.ViewModels;
using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Serialization;

namespace Mesen.Config
{
	public partial class TraceLoggerConfig : BaseWindowConfig<TraceLoggerConfig>
	{
		[ObservableProperty] public partial bool AutoRefresh { get; set; } = true;
		[ObservableProperty] public partial bool RefreshOnBreakPause { get; set; } = true;
		[ObservableProperty] public partial bool ShowToolbar { get; set; } = true;

		[ObservableProperty] public partial TraceLoggerCpuConfig NesConfig { get; set; } = new();
	}
}
