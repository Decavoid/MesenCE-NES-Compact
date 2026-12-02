using Mesen.Config;
using Mesen.Interop;
using Mesen.ViewModels;

namespace Mesen.Debugger.ViewModels
{
	public partial class DebuggerOptionsViewModel : ViewModelBase
	{
		public DebuggerConfig Config { get; }

		public DebuggerOptionsViewModel() : this(new DebuggerConfig()) { }

		public DebuggerOptionsViewModel(DebuggerConfig config)
		{
			Config = config;
		}
	}
}
