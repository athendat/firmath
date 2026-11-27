// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using AndroidX.AppCompat.Widget;

namespace Firmath.App.Maui.Vistas;

public partial class AjustesPage
{
    // Quita los filtros de color que el interruptor trae del tema anterior y deja que MAUI vuelva a pintarlo.
    static partial void RefrescarInterruptorEnLaPlataforma(Switch interruptor)
    {
        if (interruptor.Handler?.PlatformView is SwitchCompat nativo)
        {
            nativo.TrackDrawable?.ClearColorFilter();
            nativo.ThumbDrawable?.ClearColorFilter();
            nativo.Invalidate();
        }

        interruptor.Handler?.UpdateValue(nameof(Switch.OnColor));
        interruptor.Handler?.UpdateValue("TrackColor");
        interruptor.Handler?.UpdateValue(nameof(Switch.ThumbColor));
    }
}
