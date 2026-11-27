// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Android.Views.Accessibility;

using AndroidX.Core.View;
using AndroidX.Core.View.Accessibility;

using View = Android.Views.View;

namespace Firmath.App.Maui.Controles;

public sealed partial class ChipMarcable
{
    // TalkBack lo anuncia como casilla: "marcada" o "no marcada".
    partial void AlCambiarElHandlerEnLaPlataforma()
    {
        if (Handler?.PlatformView is View vista)
        {
            ViewCompat.SetAccessibilityDelegate(vista, new ComoCasilla(this, ViewCompat.GetAccessibilityDelegate(vista)));
        }
    }

    partial void AlCambiarElEstadoEnLaPlataforma() =>
        (Handler?.PlatformView as View)?.SendAccessibilityEvent(EventTypes.ViewClicked);

    private sealed class ComoCasilla(ChipMarcable chip, AccessibilityDelegateCompat? interno) : AccessibilityDelegateCompat
    {
        public override void OnInitializeAccessibilityNodeInfo(View? host, AccessibilityNodeInfoCompat? info)
        {
            if (interno is not null)
            {
                interno.OnInitializeAccessibilityNodeInfo(host, info);
            }
            else
            {
                base.OnInitializeAccessibilityNodeInfo(host, info);
            }

            if (info is not null)
            {
                info.ClassName = "android.widget.CheckBox";
                info.Checkable = true;
                info.Checked = chip.IsChecked ? AccessibilityNodeInfoCompat.CheckedStateTrue : AccessibilityNodeInfoCompat.CheckedStateFalse;
            }
        }
    }
}
