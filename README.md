# Tree Sort · Análisis y Benchmarking (C# .NET 10)

Proyecto final de **Estructura de Datos** · Ing. en Informática · TecNM Campus Monclova.
Algoritmo asignado: **Tree Sort** (ordenar insertando en un árbol binario de búsqueda y leyéndolo en InOrden),
con dos variantes: **BST simple** y **AVL** (balanceado).

## Entregables

| Entregable | Enlace |
|---|---|
| Video en YouTube (público y listado) | _pendiente: pega aquí el enlace_ |
| Presentación (PDF) | [`docs/Tree_Sort_Presentacion.pdf`](docs/Tree_Sort_Presentacion.pdf) |

## Estructura de la solución

```
TreeSortAlgorithm.sln
├─ TreeSort.Core/         Biblioteca compartida (net10.0)
│   ├─ TreeSorter.cs        El algoritmo: genérico, iterativo, BST/AVL, métricas, Stopwatch
│   ├─ TreeNode.cs          Nodo del árbol + cálculo de posiciones para dibujarlo
│   ├─ DataGenerator.cs     Datos de prueba (int, double, char, string, Estudiante) y escenarios
│   ├─ CsvLoader.cs         Lectura de CSV
│   └─ Estudiante.cs        Tipo propio para demostrar la estabilidad
├─ TreeSort.ConsoleApp/   Aplicación de consola: demo de tipos + benchmark (net10.0)
├─ TreeSort.WinForms/     Aplicación de escritorio Windows Forms (net10.0-windows)
└─ datos_ejemplo/         CSV de ejemplo para el botón «Cargar CSV…»
```

## Cómo ejecutarlo

Requisitos: **.NET 10 SDK** (Visual Studio 2026 o la CLI de `dotnet`). La app de escritorio solo corre en Windows.

**Visual Studio:** abre `TreeSortAlgorithm.sln` y elige como proyecto de inicio `TreeSort.WinForms` o `TreeSort.ConsoleApp`.

**CLI:**
```bash
# Consola (usa Release para medir bien los tiempos)
dotnet run -c Release --project TreeSort.ConsoleApp                 # menú interactivo
dotnet run -c Release --project TreeSort.ConsoleApp -- --demo       # int, double, char, string en ambos sentidos
dotnet run -c Release --project TreeSort.ConsoleApp -- --bench      # n = 100, 1 000, 10 000, 50 000
dotnet run -c Release --project TreeSort.ConsoleApp -- --quick      # n = 100, 1 000, 5 000
dotnet run -c Release --project TreeSort.ConsoleApp -- --sizes 100,1000,100000 --type string --csv resultados.csv

# Escritorio (Windows)
dotnet run --project TreeSort.WinForms
```

Opciones de la consola: `--demo`, `--bench`, `--quick`, `--sizes a,b,c`, `--type int|double|char|string`,
`--repeat N` (mejor de N mediciones, default 3), `--csv ruta.csv`, `--force` (no omitir BST + datos ordenados con n > 50 000).

## Cumplimiento de la especificación

| Requisito | Dónde |
|---|---|
| Implementación propia, sin `Array.Sort`, `List.Sort` ni `OrderBy` para ordenar | `TreeSorter<T>`. `Array.Sort` se usa **solo** en el benchmark como referencia para validar el resultado y comparar tiempos; `OrderBy` solo para *preparar* datos de prueba (`DataGenerator`) |
| Genérico (`IComparable<T>` / `Comparison<T>`) | `TreeSorter<T>(Comparison<T>? cmp, ...)`; sin comparador usa `Comparer<T>.Default` (orden natural) |
| `int`, `double`, `char`, `string` | Demo de la consola, benchmark `--type`, y combo «Tipo de dato» de la app. Además `Estudiante` (tipo propio) |
| Ascendente y descendente | Descendente = **invertir el comparador** `cmp(b, a)` (no la lista final), así los iguales siguen a la derecha y se conserva la estabilidad |
| Contadores de comparaciones y movimientos + `Stopwatch` | `SortStats` (ver abajo) |
| Consola con benchmark masivo | `TreeSort.ConsoleApp`: tamaños × (aleatorio, ascendente, descendente, mejor caso) × (BST, AVL) |
| Windows Forms: cargar/generar datos, original vs ordenada, tiempos y operaciones | `TreeSort.WinForms` |

## Resultados del benchmark

Tipo `int` (permutación de 1..n, semilla 42), mejor de 3 mediciones, build **Release**. Comando usado:

```bash
dotnet run -c Release --project TreeSort.ConsoleApp -- --bench --csv docs/benchmark/resultados.csv
```

Todos los resultados se validaron contra `Array.Sort` (solo como referencia) y la columna «Estable» salió «Sí» en todas las filas.
Datos completos: [`docs/benchmark/resultados.csv`](docs/benchmark/resultados.csv) y [`docs/benchmark/salida_consola.txt`](docs/benchmark/salida_consola.txt).

| n | Escenario | Comparaciones BST | Comparaciones AVL | Altura BST / AVL | Rotaciones AVL | Tiempo BST (ms) | Tiempo AVL (ms) |
|---:|---|---:|---:|---:|---:|---:|---:|
| 100 | Aleatorio | 592 | 551 | 14 / 8 | 71 | 0.029 | 0.037 |
| 100 | Ya ascendente | 4,950 | 573 | 100 / 7 | 93 | 0.075 | 0.034 |
| 100 | Ya descendente | 4,950 | 573 | 100 / 7 | 93 | 0.091 | 0.037 |
| 100 | Mejor caso | 480 | 480 | 7 / 7 | 0 | 0.022 | 0.035 |
| 1,000 | Aleatorio | 10,279 | 8,683 | 21 / 11 | 712 | 0.326 | 0.553 |
| 1,000 | Ya ascendente | 499,500 | 8,977 | 1000 / 10 | 990 | 6.204 | 0.432 |
| 1,000 | Ya descendente | 499,500 | 8,977 | 1000 / 10 | 990 | 7.348 | 0.440 |
| 1,000 | Mejor caso | 7,987 | 7,987 | 10 / 10 | 0 | 0.222 | 0.377 |
| 10,000 | Aleatorio | 153,574 | 121,388 | 30 / 16 | 6,932 | 1.507 | 2.389 |
| 10,000 | Ya ascendente | 49,995,000 | 123,617 | 10000 / 14 | 9,986 | 107.9 | 2.020 |
| 10,000 | Ya descendente | 49,995,000 | 123,617 | 10000 / 14 | 9,986 | 164.5 | 1.286 |
| 10,000 | Mejor caso | 113,631 | 113,631 | 14 / 14 | 0 | 0.860 | 1.153 |
| 50,000 | Aleatorio | 907,505 | 723,874 | 34 / 19 | 34,948 | 11.239 | 15.447 |
| 50,000 | Ya ascendente | 1,249,975,000 | 734,465 | 50000 / 16 | 49,984 | 2,905.6 | 8.623 |
| 50,000 | Ya descendente | 1,249,975,000 | 734,465 | 50000 / 16 | 49,984 | 2,600.4 | 6.192 |
| 50,000 | Mejor caso | 684,481 | 684,481 | 16 / 16 | 0 | 4.135 | 4.820 |

> **Las comparaciones son exactas y no dependen de la máquina.** Los tiempos sí dependen del equipo (estos se midieron en un entorno de pruebas de 2 núcleos); vuelve a ejecutar el benchmark en tu computadora y compara.

### Teoría vs práctica

| Caso | Teoría | Lo medido |
|---|---|---|
| BST con datos ya ordenados (peor caso) | n(n−1)/2 comparaciones, O(n²), altura n | n = 50,000 → 1,249,975,000 comparaciones, altura 50,000 (coincide exactamente) |
| BST con datos aleatorios (caso promedio) | Θ(n log n) | n = 50,000 → 907,505 comparaciones, altura 34 |
| AVL con cualquier orden | ≤ ~n·log₂n, O(n log n) | n = 50,000 ya ordenado → 734,465 comparaciones, altura 16 |
| Mejor caso (árbol perfectamente balanceado) | ≈ n·log₂n − n | n = 100 → 480 comparaciones, altura 7 |

Crecimiento empírico de las comparaciones, `c(n) ≈ n^k`:

| Árbol | Escenario | Exponente k (n = 1,000 → 50,000) | Interpretación |
|---|---|---:|---|
| BST simple | Aleatorio | 1.15 | O(n log n) |
| BST simple | Ya ascendente | 2.00 | O(n²) cuadrático |
| BST simple | Ya descendente | 2.00 | O(n²) cuadrático |
| BST simple | Mejor caso | 1.14 | O(n log n) |
| AVL | Aleatorio | 1.13 | O(n log n) |
| AVL | Ya ascendente | 1.13 | O(n log n) |
| AVL | Ya descendente | 1.13 | O(n log n) |
| AVL | Mejor caso | 1.14 | O(n log n) |

### Complejidad de Tree Sort

| | BST simple | AVL |
|---|---|---|
| Mejor caso | Ω(n log n) | Ω(n log n) |
| Caso promedio | Θ(n log n) | Θ(n log n) |
| Peor caso | **O(n²)** (datos ya ordenados) | O(n log n) |
| Espacio extra | O(n) | O(n) |
| Estable | Sí (iguales a la derecha) | Sí |
| In-place | No | No |

## Métricas (`SortStats`)

- **Comparaciones**: cada llamada al comparador (todas ocurren al insertar). Contador exacto.
- **Intercambios**: siempre **0** — Tree Sort nunca intercambia dos datos de lugar.
- **Movimientos**: un dato escrito en la salida (n) + cada rotación del AVL.
- **Rotaciones**: solo AVL.
- **Altura**: niveles del árbol final (se mide con una cola, sin recursión).
- **Tiempo**: `Stopwatch` alrededor de las dos fases (insertar + InOrden). Se reporta en ms y en *ticks* (la frecuencia depende del sistema: `Stopwatch.Frequency`). La verificación de orden/estabilidad se hace **fuera** del cronómetro y no cuenta comparaciones.

## Detalles de diseño que conviene saber

- **Iterativo**: inserción con ciclo, recorrido InOrden con pila explícita, altura con cola. Un árbol degenerado de 30 000 nodos no desborda la pila de llamadas.
- **Estable**: los iguales se mandan a la derecha. En la app puedes elegir «Izquierda» para ver cómo se rompe la estabilidad (índices originales en rojo). Las rotaciones del AVL no alteran el orden InOrden, así que el AVL también es estable.
- **No es in-place**: un nodo por dato → memoria extra O(n).
- **Datos de prueba enteros**: son una permutación de 1..n (sin repetidos), como en la teoría. Por eso los conteos salen exactos: n = 100 ya ordenado con BST = **4 950** = n(n−1)/2; con AVL = **573**; mejor caso = **480**.
- **Benchmark**: calentamiento del JIT antes de medir, `GC.Collect()` entre mediciones, semilla fija (42), mejor de N repeticiones. Para strings usa comparación ordinal (la de cultura es mucho más lenta y falsearía el análisis).
- Con `char` aleatorio (solo 52 letras distintas, muchísimos repetidos) el BST simple se degrada aunque los datos sean «aleatorios»: los iguales siempre bajan por la derecha. Es un buen ejemplo de por qué conviene el AVL.

## La app de escritorio

- **Datos**: tipo, escenario (aleatorio, ya ascendente/descendente, mejor caso, muchos repetidos), cantidad, **Generar** o **Cargar CSV…**.
- **Algoritmo**: BST simple / AVL · ascendente / descendente · iguales a derecha / izquierda.
- **Ordenar**: ejecuta el algoritmo real, mide y llena las tarjetas (tiempo, comparaciones, movimientos, rotaciones, altura, estabilidad).
- **Animar**: muestra Tree Sort paso a paso (hasta 150 datos): arriba las barras de la **entrada** se iluminan al insertarse; en medio se dibuja el **árbol** (con el camino de comparaciones en ámbar y las rotaciones del AVL); abajo la **salida** se llena con el recorrido InOrden. Velocidad, pausa y reinicio.
- Pestañas **Visualización**, **Listas** (original vs ordenada, con grupos de iguales y `#posición original`), **Análisis** (teoría contra lo medido).
- **Exportar CSV** guarda el resultado.

Formato de los CSV: valores separados por coma, punto y coma o salto de línea (la primera línea puede ser un encabezado; las que empiezan con `#` se ignoran). Para estudiantes: `Nombre,Calificacion`. Decimales con punto.

## Capturas de pantalla

| | |
|---|---|
| ![Inicio](docs/capturas/01_inicio.png) **Inicio**: datos, algoritmo y tarjetas de métricas | ![Inserción](docs/capturas/02_animacion_insercion.png) **Animación, fase 1**: cada barra de entrada se inserta en el árbol |
| ![InOrden](docs/capturas/03_animacion_inorden.png) **Animación, fase 2**: el recorrido InOrden llena la salida | ![Listas](docs/capturas/04_listas.png) **Listas**: original contra ordenada |
| ![Análisis](docs/capturas/05_analisis.png) **Análisis**: teoría contra lo medido | ![BST peor caso](docs/capturas/06_bst_peor_caso.png) **BST con datos ordenados**: el árbol degenera en una lista |
| ![AVL](docs/capturas/07_avl.png) **AVL**: mismo dato, árbol balanceado | ![Estabilidad](docs/capturas/08_estabilidad.png) **Estabilidad**: estudiantes con la misma calificación |

---
Autor: Sebastian Ponce Carmona · I25050377 · Ing. en Informática · TecNM Campus Monclova
