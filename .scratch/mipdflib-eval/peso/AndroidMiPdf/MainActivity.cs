// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

namespace AndroidMiPdf;

[Activity(Label = "miPDFlib eval", MainLauncher = true)]
public class MainActivity : Activity
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        var d = MiPdf.PdfDocument.Create(); d.AddPage();
        var r = MiPdf.Signatures.PdfSignatureValidator.Validate(d.ToArray());
        var img = MiPdf.Rendering.PdfRenderer.Render(d.GetPage(1));
        SetContentView(new Android.Widget.TextView(this) { Text = $"miPDFlib: firmas={r.Count}, render {img.Width}x{img.Height}" });
    }
}
