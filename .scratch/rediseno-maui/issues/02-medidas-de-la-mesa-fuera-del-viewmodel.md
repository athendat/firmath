# 02: Cada app decide las medidas de su Mesa

**What to build:** El ViewModel de la Mesa deja de imponer medidas de diseño de Windows y solo expone el estado: si hay recientes y los datos de cada uno. Windows define sus alturas en su propia vista, y su Mesa se ve exactamente igual que hoy. Así la Mesa de Android puede tener otras medidas (ticket 05).

**Blocked by:** None (can start immediately).

**Status:** ready-for-agent

- [ ] El ViewModel de la Mesa ya no expone la altura de la fila ni la de la zona de apertura. Conserva si hay recientes y los datos de cada uno.
- [ ] Windows define como recursos de su vista la fila de 56, la zona de 280 con recientes y la de 420 sin ellos, y los elige según haya recientes o no.
- [ ] La Mesa de Windows se ve igual que antes, con recientes y sin ellos.
- [ ] Las pruebas de recientes comprueban el estado, no los píxeles.
- [ ] La prueba estática de recursos de Windows pasa con los recursos nuevos.
- [ ] Windows x64 compila con 0 errores y 0 advertencias, Android compila y todas las pruebas pasan.
