// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Android.Views;
using Android.Views.Accessibility;
using Android.Widget;

using AndroidX.Core.View;
using AndroidX.Core.View.Accessibility;

using Microsoft.Maui.Handlers;

using View = Android.Views.View;

namespace Firmath.App.Maui.Servicios;

/// <summary>
/// Los campos de contraseña no dejan que un lector de pantalla (TalkBack, uiautomator) lea lo escrito. Sin esto, MAUI
/// publicaba el texto del campo junto a su etiqueta («Contraseña del certificado, abc123»). Con esto, el nodo de
/// accesibilidad lleva solo la etiqueta (SemanticProperties.Description) y nunca el contenido.
/// Se comprueba en el emulador con <c>uiautomator dump</c>: el nodo del campo no debe contener lo escrito.
/// </summary>
internal static class ContrasenaSinContenidoParaAccesibilidad
{
    public static void Registrar() =>
        EntryHandler.Mapper.AppendToMapping("ContrasenaSinContenidoParaAccesibilidad", (handler, entry) =>
        {
            if (entry.IsPassword && handler.PlatformView is EditText campo)
            {
                ViewCompat.SetAccessibilityDelegate(campo, new SinContenido(ViewCompat.GetAccessibilityDelegate(campo)));
            }
        });

    private sealed class SinContenido(AccessibilityDelegateCompat? interno) : AccessibilityDelegateCompat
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
                info.Text = null;
                info.Password = true;
            }
        }

        public override void OnPopulateAccessibilityEvent(View? host, AccessibilityEvent? e)
        {
            if (interno is not null)
            {
                interno.OnPopulateAccessibilityEvent(host, e);
            }
            else
            {
                base.OnPopulateAccessibilityEvent(host, e);
            }

            e?.Text?.Clear();
            if (e is not null)
            {
                e.BeforeText = null;
            }
        }
    }
}
