// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Android.Views;

using Firmath.Presentation.Colocar;

using AndroidView = Android.Views.View;

namespace Firmath.App.Maui.Servicios;

/// <summary>
/// Los dedos sobre la hoja de Colocar. Un toque pone la apariencia en ese punto; un dedo sobre el recuadro lo mueve, sobre
/// una esquina cambia su tamaño, y sobre el resto de la hoja la desplaza si está ampliada; dos dedos (pellizcar) amplían.
/// Todo se hace aquí con el <see cref="MotionEvent"/> de Android, sobre una vista que no se mueve ni se escala, para que
/// las coordenadas del dedo no cambien mientras se arrastra. Las medidas las convierte <see cref="VisorDeColocar"/> y las
/// posiciones las valida el <see cref="ColocarViewModel"/>.
/// </summary>
internal sealed class GestosDeHoja : Java.Lang.Object, AndroidView.IOnTouchListener
{
    private enum Modo { Ninguno, Tocar, Mover, Redimensionar, Desplazar, Pellizcar }

    private readonly ColocarViewModel _vm;
    private readonly VisorDeColocar _visor;
    private readonly Action _redibujar;
    private readonly float _densidad;
    private readonly float _holgura;
    private readonly ScaleGestureDetector _escala;

    private Modo _modo;
    private float _inicioX;
    private float _inicioY;
    private float _ultimoX;
    private float _ultimoY;
    private double _desfaseX;
    private double _desfaseY;
    private EsquinaDelRecuadro _esquina;

    public GestosDeHoja(AndroidView vista, ColocarViewModel vm, VisorDeColocar visor, Action redibujar)
    {
        _vm = vm;
        _visor = visor;
        _redibujar = redibujar;
        _densidad = vista.Context!.Resources!.DisplayMetrics!.Density;
        _holgura = ViewConfiguration.Get(vista.Context)!.ScaledTouchSlop / _densidad;
        _escala = new ScaleGestureDetector(vista.Context, new Pellizco(this));
    }

    public bool OnTouch(AndroidView? v, MotionEvent? e)
    {
        if (v is null || e is null)
        {
            return false;
        }

        _escala.OnTouchEvent(e);
        switch (e.ActionMasked)
        {
            case MotionEventActions.Down:
                // Dentro del ScrollView de la pantalla, el dedo es de la hoja.
                v.Parent?.RequestDisallowInterceptTouchEvent(true);
                Empezar(e.GetX() / _densidad, e.GetY() / _densidad);
                break;
            case MotionEventActions.PointerDown:
                _modo = Modo.Pellizcar;
                (_ultimoX, _ultimoY) = Centro(e);
                break;
            case MotionEventActions.Move:
                Mover(e);
                break;
            case MotionEventActions.PointerUp:
                // Queda un dedo: hasta que se levante, ya no hace nada (evita saltos).
                _modo = Modo.Ninguno;
                break;
            case MotionEventActions.Up:
                if (_modo == Modo.Tocar)
                {
                    Colocar(e.GetX() / _densidad, e.GetY() / _densidad);
                }

                _modo = Modo.Ninguno;
                break;
            case MotionEventActions.Cancel:
                _modo = Modo.Ninguno;
                break;
            default:
                break;
        }

        return true;
    }

    // Qué hace el dedo según dónde cae: una esquina, el recuadro o el resto de la hoja.
    private void Empezar(float x, float y)
    {
        (_inicioX, _inicioY, _ultimoX, _ultimoY) = (x, y, x, y);
        _modo = Modo.Tocar;
        if (!_vm.RecuadroVisible)
        {
            return;
        }

        var (px, py) = _visor.APagina(x, y);
        var izquierda = _vm.RecuadroX;
        var arriba = _vm.RecuadroY;
        var derecha = izquierda + _vm.RecuadroAncho;
        var abajo = arriba + _vm.RecuadroAlto;

        // Esquinas: se tolera una zona táctil más grande que el círculo que se ve.
        var margen = 22 / _visor.Escala;
        foreach (var (esquina, ex, ey) in new[]
        {
            (EsquinaDelRecuadro.ArribaIzquierda, izquierda, arriba),
            (EsquinaDelRecuadro.ArribaDerecha, derecha, arriba),
            (EsquinaDelRecuadro.AbajoIzquierda, izquierda, abajo),
            (EsquinaDelRecuadro.AbajoDerecha, derecha, abajo),
        })
        {
            if (Math.Abs(px - ex) <= margen && Math.Abs(py - ey) <= margen)
            {
                (_modo, _esquina, _desfaseX, _desfaseY) = (Modo.Redimensionar, esquina, ex - px, ey - py);
                return;
            }
        }

        if (px >= izquierda && px <= derecha && py >= arriba && py <= abajo)
        {
            (_modo, _desfaseX, _desfaseY) = (Modo.Mover, px - izquierda, py - arriba);
        }
    }

    private void Mover(MotionEvent e)
    {
        if (e.PointerCount > 1)
        {
            // Dos dedos: el zoom lo hace el detector; aquí se sigue el punto medio para desplazar la hoja.
            var (cx, cy) = Centro(e);
            if (_modo == Modo.Pellizcar)
            {
                _visor.Desplazar(cx - _ultimoX, cy - _ultimoY);
                _redibujar();
            }

            (_ultimoX, _ultimoY) = (cx, cy);
            return;
        }

        var x = e.GetX() / _densidad;
        var y = e.GetY() / _densidad;
        switch (_modo)
        {
            case Modo.Tocar when Math.Abs(x - _inicioX) > _holgura || Math.Abs(y - _inicioY) > _holgura:
                _modo = Modo.Desplazar;
                goto case Modo.Desplazar;
            case Modo.Desplazar:
                _visor.Desplazar(x - _ultimoX, y - _ultimoY);
                break;
            case Modo.Mover:
                var (mx, my) = _visor.APagina(x, y);
                _vm.MoverA(mx - _desfaseX, my - _desfaseY);
                break;
            case Modo.Redimensionar:
                var (rx, ry) = _visor.APagina(x, y);
                _vm.ArrastrarEsquina(_esquina, rx + _desfaseX, ry + _desfaseY);
                break;
            default:
                return;
        }

        (_ultimoX, _ultimoY) = (x, y);
        _redibujar();
    }

    // Un toque sin arrastrar: la apariencia aparece centrada en ese punto (solo dentro de la hoja).
    private void Colocar(float x, float y)
    {
        var (px, py) = _visor.APagina(x, y);
        if (px >= 0 && py >= 0 && px <= _vm.AnchoDePagina && py <= _vm.AltoDePagina)
        {
            _vm.ColocarEn(px, py);
            _redibujar();
        }
    }

    // El punto medio de los dedos, en dp.
    private (float X, float Y) Centro(MotionEvent e)
    {
        float sx = 0, sy = 0;
        for (var i = 0; i < e.PointerCount; i++)
        {
            sx += e.GetX(i);
            sy += e.GetY(i);
        }

        return (sx / e.PointerCount / _densidad, sy / e.PointerCount / _densidad);
    }

    private sealed class Pellizco(GestosDeHoja gestos) : ScaleGestureDetector.SimpleOnScaleGestureListener
    {
        public override bool OnScale(ScaleGestureDetector detector)
        {
            ArgumentNullException.ThrowIfNull(detector);
            gestos._visor.Pellizcar(detector.ScaleFactor, detector.FocusX / gestos._densidad, detector.FocusY / gestos._densidad);
            gestos._redibujar();
            return true;
        }
    }
}
