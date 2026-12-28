using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui.Devices;

namespace GermanWhist;

public partial class App : Application
{
	public App()
	{
		InitializeComponent();
	}

	protected override Window CreateWindow(IActivationState? activationState)
	{
		var display = DeviceDisplay.Current.MainDisplayInfo;
		var density = display.Density > 0 ? display.Density : 1;
		var halfScreenWidth = display.Width > 0 ? (display.Width / density) / 2 : 960;

		return new Window(new AppShell())
		{
			Width = halfScreenWidth
		};
	}
}