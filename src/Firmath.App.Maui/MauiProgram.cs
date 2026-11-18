using Firmath.Pdf.MiPdf;

using Microsoft.Extensions.Logging;

namespace Firmath.App.Maui;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
				fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
			});

		builder.Services.AddFirmath<MiPdfEngine>();

#if DEBUG
		builder.Logging.AddDebug();
#endif

		return builder.Build();
	}
}
