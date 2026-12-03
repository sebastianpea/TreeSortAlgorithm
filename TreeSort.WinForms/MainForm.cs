using System.Drawing.Drawing2D;
using TreeSort.Core;
using TreeSort.WinForms.Controls;
using TreeSort.WinForms.Data;

namespace TreeSort.WinForms;

/// <summary>
/// Ventana principal: genera o carga datos (int, double, char, string, Estudiante), los ordena con Tree Sort
/// (BST simple o AVL, ascendente o descendente) y muestra barras animadas, el árbol, las listas y las métricas.
/// Toda la interfaz se construye por código (no hay diseñador).
/// </summary>
internal sealed class MainForm : Form
{
    private const int MaxViz = 300;       // máximo de datos que se dibujan (barras y árbol)
    private const int MaxAnim = 150;      // máximo de datos para animar paso a paso
    private const int MaxList = 3000;     // máximo de renglones en las listas
    private const int SideW = 256;
    private static readonly int[] DelayByLevel = { 900, 600, 400, 260, 170, 110, 70, 40, 20, 8 };
    private static readonly Color[] GroupColors =
    {
        Theme.Amber, Theme.Teal, Color.FromArgb(180, 140, 255), Color.FromArgb(255, 130, 185), Theme.Green, Color.FromArgb(255, 150, 90)
    };

    // ---- barra lateral
    private readonly ComboBox cmbTipo = new(), cmbEscenario = new();
    private readonly NumericUpDown numN = new();
    private readonly PillButton btnGenerar = new(), btnCsv = new(), btnOrdenar = new() { Primary = true },
        btnAnimar = new(), btnPausa = new(), btnReiniciar = new(), btnExportar = new();
    private readonly Segmented segArbol = new(), segDir = new(), segEmp = new();
    private readonly SpeedSlider slider = new();

    // ---- contenido
    private readonly MetricCard cTiempo = new() { Title = "Tiempo", Accent = Theme.Accent },
        cComp = new() { Title = "Comparaciones", Accent = Theme.Amber },
        cMov = new() { Title = "Movimientos", Accent = Theme.Teal },
        cRot = new() { Title = "Rotaciones AVL", Accent = Theme.Accent2 },
        cAlt = new() { Title = "Altura del árbol", Accent = Theme.Green },
        cEst = new() { Title = "Estabilidad", Accent = Color.FromArgb(255, 130, 185) };
    private readonly Segmented tabs = new();
    private readonly BarsPanel bars = new();
    private readonly TreePanel tree = new();
    private readonly ListBox lstOrig = new(), lstSort = new();
    private readonly Label lblOrig = new(), lblSort = new(), lblStatus = new();
    private readonly RichTextBox rtb = new();
    private readonly Control[] pages = new Control[3];
    private readonly ToolTip tip = new();

    // ---- estado
    private DataSession _session = DataSession.Create(DataKind.Enteros);
    private SortOutcome? _last;
    private IAnimator? _anim;
    private readonly System.Windows.Forms.Timer _timer = new();
    private readonly Random _rnd = new();
    private bool _busy, _loading;

    public MainForm()
    {
        Text = "Tree Sort · Estructura de Datos · TecNM Campus Monclova";
        AutoScaleDimensions = new SizeF(96f, 96f);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(1320, 820);
        MinimumSize = new Size(1140, 780);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Theme.Bg;
        ForeColor = Theme.Text;
        Font = Theme.Body;
        DoubleBuffered = true;

        BuildUi();
        _timer.Tick += (_, _) => OnAnimTick();
        Load += (_, _) => OnFirstLoad();
        FormClosed += (_, _) => _timer.Stop();
    }

    // =====================================================================================
    //  CONSTRUCCIÓN DE LA INTERFAZ
    // =====================================================================================

    private void BuildUi()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Theme.Bg,
            Margin = Padding.Empty, Padding = Padding.Empty
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 74));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var header = new BufferedPanel { Dock = DockStyle.Fill, BackColor = Theme.Bg, Margin = Padding.Empty };
        header.Paint += PaintHeader;
        root.Controls.Add(header, 0, 0);

        var body = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Theme.Bg,
            Margin = Padding.Empty, Padding = Padding.Empty
        };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 322));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        body.Controls.Add(BuildSidebar(), 0, 0);
        body.Controls.Add(BuildContent(), 1, 0);
        root.Controls.Add(body, 0, 1);

        Controls.Add(root);
    }

    private Control BuildSidebar()
    {
        var side = new BufferedPanel
        {
            Dock = DockStyle.Fill, BackColor = Theme.Surface, Padding = new Padding(22, 8, 20, 12), Margin = Padding.Empty
        };
        side.Paint += (_, e) =>
        {
            using var pen = new Pen(Theme.Border);
            e.Graphics.DrawLine(pen, side.Width - 1, 0, side.Width - 1, side.Height);
        };

        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false,
            AutoScroll = true, BackColor = Theme.Surface, Margin = Padding.Empty
        };
        side.Controls.Add(flow);

        // ---- DATOS
        flow.Controls.Add(Caption("Datos"));
        StyleCombo(cmbTipo, "Números enteros (int)", "Números decimales (double)", "Letras (char)",
                   "Palabras (string)", "Estudiantes (tipo propio)");
        StyleCombo(cmbEscenario, "Aleatorio", "Ya ascendente  ·  peor caso BST", "Ya descendente  ·  peor caso BST",
                   "Mejor caso  ·  mediana primero", "Muchos repetidos  ·  ver estabilidad");
        flow.Controls.Add(Field("Tipo de dato", cmbTipo));
        flow.Controls.Add(Field("Escenario", cmbEscenario));

        numN.Minimum = 1; numN.Maximum = 100_000; numN.Value = 24;
        numN.BackColor = Theme.Surface2; numN.ForeColor = Theme.Text; numN.BorderStyle = BorderStyle.FixedSingle;
        numN.Font = Theme.Body; numN.Width = SideW; numN.ThousandsSeparator = true;
        flow.Controls.Add(Field("Cantidad de datos (n)", numN));

        btnGenerar.Text = "Generar"; btnCsv.Text = "Cargar CSV…";
        flow.Controls.Add(Row2(btnGenerar, btnCsv, 40));

        // ---- ÁRBOL / DIRECCIÓN / EMPATES
        flow.Controls.Add(Caption("Algoritmo"));
        segArbol.Items = new[] { "BST simple", "AVL" };
        segDir.Items = new[] { "↑  Ascendente", "↓  Descendente" };
        segEmp.Items = new[] { "Derecha (estable)", "Izquierda" };
        foreach (var s in new[] { segArbol, segDir, segEmp }) s.Width = SideW;
        flow.Controls.Add(Field("Tipo de árbol", segArbol));
        flow.Controls.Add(Field("Dirección del orden", segDir));
        flow.Controls.Add(Field("Dónde van los datos iguales", segEmp));

        // ---- ACCIONES
        flow.Controls.Add(Caption("Acciones"));
        btnOrdenar.Text = "▶   Ordenar"; btnOrdenar.Width = SideW; btnOrdenar.Height = 44;
        btnOrdenar.Margin = new Padding(0, 0, 0, 8);
        flow.Controls.Add(btnOrdenar);
        btnAnimar.Text = "Animar"; btnPausa.Text = "Pausa";
        flow.Controls.Add(Row2(btnAnimar, btnPausa, 40));
        btnReiniciar.Text = "Reiniciar"; btnExportar.Text = "Exportar CSV";
        flow.Controls.Add(Row2(btnReiniciar, btnExportar, 40));

        slider.Width = SideW; slider.Value = 5;
        flow.Controls.Add(Field("Velocidad de la animación", slider));

        // ---- eventos
        cmbTipo.SelectedIndexChanged += (_, _) => { if (!_loading) RebuildSession(); };
        cmbEscenario.SelectedIndexChanged += (_, _) => { if (!_loading) GenerateData(); };
        btnGenerar.Click += (_, _) => GenerateData();
        btnCsv.Click += (_, _) => LoadCsvDialog();
        segArbol.SelectedIndexChanged += (_, _) => OptionsChanged();
        segDir.SelectedIndexChanged += (_, _) => OptionsChanged();
        segEmp.SelectedIndexChanged += (_, _) => OptionsChanged();
        btnOrdenar.Click += async (_, _) => await SortAsync(visualize: true);
        btnAnimar.Click += (_, _) => StartAnimation();
        btnPausa.Click += (_, _) => TogglePause();
        btnReiniciar.Click += (_, _) => { StopAnimation(); ResetResults(); PrepareAnimator(); Status("Reiniciado."); };
        btnExportar.Click += (_, _) => ExportCsvDialog();
        slider.ValueChanged += (_, _) => _timer.Interval = DelayByLevel[slider.Value - 1];

        tip.SetToolTip(btnAnimar, $"Muestra Tree Sort paso a paso (hasta {MaxAnim} datos).");
        tip.SetToolTip(btnOrdenar, "Ordena con el algoritmo real y mide tiempo y comparaciones.");
        tip.SetToolTip(segEmp, "Con los iguales a la derecha el algoritmo es estable; a la izquierda deja de serlo.");
        tip.SetToolTip(btnCsv, "Enteros/decimales/letras/palabras: valores separados por coma o salto de línea.\nEstudiantes: Nombre,Calificacion en cada línea.");

        return side;
    }

    private Control BuildContent()
    {
        var content = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = Theme.Bg,
            Padding = new Padding(20, 14, 20, 8), Margin = Padding.Empty
        };
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 98));
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
        content.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));

        // ---- tarjetas de métricas
        var cards = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 6, RowCount = 1, BackColor = Theme.Bg, Margin = Padding.Empty
        };
        for (int i = 0; i < 6; i++) cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / 6));
        var all = new[] { cTiempo, cComp, cMov, cRot, cAlt, cEst };
        for (int i = 0; i < all.Length; i++)
        {
            all[i].Dock = DockStyle.Fill;
            all[i].Margin = new Padding(0, 0, i == all.Length - 1 ? 0 : 10, 10);
            cards.Controls.Add(all[i], i, 0);
        }
        content.Controls.Add(cards, 0, 0);

        // ---- pestañas
        var tabRow = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Bg, Margin = Padding.Empty };
        tabs.Items = new[] { "Visualización", "Listas", "Análisis" };
        tabs.Width = 460; tabs.Location = new Point(0, 2);
        tabs.SelectedIndexChanged += (_, _) => ShowPage(tabs.SelectedIndex);
        tabRow.Controls.Add(tabs);
        content.Controls.Add(tabRow, 0, 1);

        // ---- páginas
        var host = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Bg, Margin = Padding.Empty };

        // página 0: barras + árbol
        var viz = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Theme.Bg, Margin = Padding.Empty
        };
        viz.RowStyles.Add(new RowStyle(SizeType.Percent, 44));
        viz.RowStyles.Add(new RowStyle(SizeType.Absolute, 10));
        viz.RowStyles.Add(new RowStyle(SizeType.Percent, 56));
        bars.Dock = DockStyle.Fill; bars.Margin = Padding.Empty;
        tree.Dock = DockStyle.Fill; tree.Margin = Padding.Empty;
        viz.Controls.Add(bars, 0, 0);
        viz.Controls.Add(tree, 0, 2);

        // página 1: listas
        var lists = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Theme.Bg, Margin = Padding.Empty
        };
        lists.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        lists.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        lists.Controls.Add(ListCard(lblOrig, lstOrig, new Padding(0, 0, 6, 0)), 0, 0);
        lists.Controls.Add(ListCard(lblSort, lstSort, new Padding(6, 0, 0, 0)), 1, 0);

        // página 2: análisis
        var ana = new CardPanel { Dock = DockStyle.Fill, Padding = new Padding(22, 18, 22, 14), Margin = Padding.Empty };
        rtb.ReadOnly = true; rtb.BorderStyle = BorderStyle.None; rtb.BackColor = Theme.Surface; rtb.ForeColor = Theme.Text;
        rtb.Font = Theme.Body; rtb.Dock = DockStyle.Fill; rtb.DetectUrls = false; rtb.TabStop = false;
        ana.Controls.Add(rtb);

        pages[0] = viz; pages[1] = lists; pages[2] = ana;
        foreach (var p in pages) { p.Dock = DockStyle.Fill; host.Controls.Add(p); }
        content.Controls.Add(host, 0, 2);

        // ---- barra de estado
        lblStatus.Dock = DockStyle.Fill; lblStatus.ForeColor = Theme.Muted; lblStatus.Font = Theme.Body;
        lblStatus.TextAlign = ContentAlignment.MiddleLeft; lblStatus.AutoEllipsis = true;
        content.Controls.Add(lblStatus, 0, 3);

        ConfigureList(lstOrig);
        ConfigureList(lstSort);
        ShowPage(0);
        return content;
    }

    private Control ListCard(Label title, ListBox list, Padding margin)
    {
        var card = new CardPanel { Dock = DockStyle.Fill, Padding = new Padding(14, 40, 10, 12), Margin = margin };
        title.AutoSize = true; title.Location = new Point(18, 14); title.ForeColor = Theme.Muted;
        title.Font = Theme.Caption; title.BackColor = Color.Transparent;
        card.Controls.Add(list);
        card.Controls.Add(title);
        return card;
    }

    private void ConfigureList(ListBox lb)
    {
        lb.Dock = DockStyle.Fill;
        lb.BorderStyle = BorderStyle.None;
        lb.BackColor = Theme.Surface;
        lb.ForeColor = Theme.Text;
        lb.DrawMode = DrawMode.OwnerDrawFixed;
        lb.ItemHeight = 26;
        lb.IntegralHeight = false;
        lb.DrawItem += DrawRow;
    }

    private void DrawRow(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0 || sender is not ListBox lb) return;
        var g = e.Graphics;
        Theme.Quality(g);
        var item = lb.Items[e.Index] as RowItem;
        bool sel = (e.State & DrawItemState.Selected) != 0;

        using (var bg = new SolidBrush(sel ? Theme.Surface2 : Theme.Surface))
            g.FillRectangle(bg, e.Bounds);
        if (item is null) return;

        if (item.Group >= 0)
        {
            using var gb = new SolidBrush(GroupColors[item.Group % GroupColors.Length]);
            g.FillRectangle(gb, e.Bounds.X + 2, e.Bounds.Y + 4, 4, e.Bounds.Height - 8);
        }

        using var tb = new SolidBrush(item.OrigIndex < 0 ? Theme.Muted : Theme.Text);
        using var sf = new StringFormat { LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        var textRect = new RectangleF(e.Bounds.X + 14, e.Bounds.Y, e.Bounds.Width - 78, e.Bounds.Height);
        g.DrawString(item.Text, Theme.Mono, tb, textRect, sf);

        if (item.OrigIndex >= 0)
        {
            using var ib = new SolidBrush(item.Broken ? Theme.Red : Theme.Muted);
            using var sfr = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center };
            g.DrawString("#" + item.OrigIndex, item.Broken ? Theme.BodyBold : Theme.Small, ib,
                         new RectangleF(e.Bounds.Right - 70, e.Bounds.Y, 62, e.Bounds.Height), sfr);
        }
    }

    // ---- ayudas de diseño
    private static Label Caption(string text) => new()
    {
        Text = text.ToUpperInvariant(), ForeColor = Theme.Accent, Font = Theme.Caption, AutoSize = false,
        Width = SideW, Height = 20, Margin = new Padding(0, 12, 0, 4), BackColor = Color.Transparent
    };

    private static Control Field(string label, Control c)
    {
        var p = new Panel { Width = SideW, BackColor = Theme.Surface, Margin = new Padding(0, 0, 0, 6) };
        var l = new Label
        {
            Text = label, ForeColor = Theme.Muted, Font = Theme.Small, AutoSize = false,
            Location = new Point(0, 0), Size = new Size(SideW, 16), BackColor = Color.Transparent
        };
        c.Location = new Point(0, 18);
        if (c is not ComboBox && c is not NumericUpDown) c.Width = SideW;
        p.Controls.Add(l);
        p.Controls.Add(c);
        p.Height = 18 + c.Height + 2;
        return p;
    }

    private static void StyleCombo(ComboBox c, params string[] items)
    {
        c.DropDownStyle = ComboBoxStyle.DropDownList;
        c.FlatStyle = FlatStyle.Flat;
        c.BackColor = Theme.Surface2;
        c.ForeColor = Theme.Text;
        c.Font = Theme.Body;
        c.Width = SideW;
        c.Items.AddRange(items);
        c.SelectedIndex = 0;
    }

    private static Control Row2(Control a, Control b, int height)
    {
        var t = new TableLayoutPanel
        {
            Width = SideW, Height = height, ColumnCount = 2, RowCount = 1, BackColor = Theme.Surface,
            Margin = new Padding(0, 0, 0, 8), Padding = Padding.Empty
        };
        t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        a.Dock = DockStyle.Fill; a.Margin = new Padding(0, 0, 4, 0);
        b.Dock = DockStyle.Fill; b.Margin = new Padding(4, 0, 0, 0);
        t.Controls.Add(a, 0, 0);
        t.Controls.Add(b, 1, 0);
        return t;
    }

    private void ShowPage(int index)
    {
        for (int i = 0; i < pages.Length; i++) pages[i].Visible = i == index;
    }

    private void PaintHeader(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.Quality(g);
        var hdr = (Control)sender!;

        // logotipo: un mini árbol sobre un cuadro con degradado
        var logo = new RectangleF(26, 15, 44, 44);
        using (var p = Theme.Round(logo, 12))
        using (var b = new LinearGradientBrush(logo, Theme.Accent, Theme.Accent2, 45f))
            g.FillPath(b, p);
        PointF top = new(logo.X + 22, logo.Y + 12), l = new(logo.X + 12, logo.Y + 32), r = new(logo.X + 32, logo.Y + 32);
        using (var pen = new Pen(Color.White, 2.2f)) { g.DrawLine(pen, top, l); g.DrawLine(pen, top, r); }
        foreach (var pt in new[] { top, l, r }) g.FillEllipse(Brushes.White, pt.X - 5, pt.Y - 5, 10, 10);

        using (var tb = new SolidBrush(Theme.Text)) g.DrawString("Tree Sort", Theme.Title, tb, 84, 7);
        using (var sb = new SolidBrush(Theme.Muted))
        {
            g.DrawString("Ordenamiento con árbol binario de búsqueda  ·  BST simple y AVL", Theme.Body, sb, 87, 45);
            using var sf = new StringFormat { Alignment = StringAlignment.Far };
            g.DrawString("Estructura de Datos  ·  Ing. en Informática  ·  TecNM Campus Monclova", Theme.Body, sb,
                         new RectangleF(0, 28, hdr.Width - 26, 22), sf);
        }

        using var line = new LinearGradientBrush(new Rectangle(0, hdr.Height - 2, Math.Max(1, hdr.Width), 2),
                                                 Theme.Accent, Theme.Accent2, 0f);
        g.FillRectangle(line, 0, hdr.Height - 2, hdr.Width, 2);
    }

    // =====================================================================================
    //  LÓGICA
    // =====================================================================================

    private bool Desc => segDir.SelectedIndex == 1;
    private TreeKind Kind => segArbol.SelectedIndex == 1 ? TreeKind.Avl : TreeKind.BstSimple;
    private TiePlacement Ties => segEmp.SelectedIndex == 1 ? TiePlacement.Left : TiePlacement.Right;

    private void OnFirstLoad()
    {
        _timer.Interval = DelayByLevel[slider.Value - 1];
        _loading = true;
        cmbTipo.SelectedIndex = 0;
        cmbEscenario.SelectedIndex = 0;
        _loading = false;
        RebuildSession();
    }

    private void RebuildSession()
    {
        _session = DataSession.Create((DataKind)cmbTipo.SelectedIndex);
        GenerateData();
    }

    private void GenerateData()
    {
        if (_busy) return;
        StopAnimation();
        _session.Generate((int)numN.Value, (Scenario)cmbEscenario.SelectedIndex, _rnd);
        AfterDataChanged($"Se generaron {_session.Count:N0} datos ({cmbTipo.Text}).");
    }

    private void AfterDataChanged(string message)
    {
        ResetResults();
        FillList(lstOrig, _session.OriginalRows());
        lblOrig.Text = $"ORIGINAL  ·  {_session.Count:N0} datos";
        lblSort.Text = "ORDENADA";
        PrepareAnimator();
        UpdateAnalysis();
        Status(message);
    }

    private void OptionsChanged()
    {
        if (_loading || _session.Count == 0) return;
        StopAnimation();
        ResetResults();
        PrepareAnimator();
        Status("Opciones cambiadas. Pulsa «Ordenar» o «Animar».");
    }

    /// <summary>Crea un animador nuevo con las opciones actuales (queda en reposo, mostrando solo la entrada).</summary>
    private void PrepareAnimator()
    {
        if (_session.Count > 0 && _session.Count <= MaxViz)
        {
            _anim = _session.CreateAnimator(Desc, Kind, Ties);
            bars.State = _anim.State;
            tree.State = _anim.State;
            bars.Placeholder = null;
            tree.Placeholder = null;
        }
        else
        {
            _anim = null;
            bars.State = null;
            tree.State = null;
            string msg = _session.Count == 0 ? "No hay datos." : $"n = {_session.Count:N0}: la gráfica y el árbol se dibujan con hasta {MaxViz} datos.\nLas métricas y las listas sí se calculan.";
            bars.Placeholder = msg;
            tree.Placeholder = msg;
        }
        bars.Invalidate();
        tree.Invalidate();
    }

    private void ResetResults()
    {
        _last = null;
        lstSort.Items.Clear();
        lblSort.Text = "ORDENADA";
        cTiempo.Set("—", "pulsa Ordenar");
        cComp.Set("—", "");
        cMov.Set("—", "");
        cRot.Set("—", "");
        cAlt.Set("—", "");
        cEst.Set("—", "");
        UpdateAnalysis();
    }

    // ---------------------------------------------------------------- ordenar (algoritmo real, con tiempo)

    private async Task SortAsync(bool visualize)
    {
        if (_busy || _session.Count == 0) return;
        StopAnimation();
        SetBusy(true);
        bool desc = Desc;
        var kind = Kind;
        var ties = Ties;
        int n = _session.Count;
        Status(n >= 20_000 && kind == TreeKind.BstSimple
            ? "Ordenando… con BST simple y datos ya ordenados esto puede tardar (O(n²))."
            : "Ordenando…");

        try
        {
            var session = _session;
            _last = await Task.Run(() => session.Sort(desc, kind, ties));
        }
        catch (Exception ex)
        {
            SetBusy(false);
            MessageBox.Show(this, ex.Message, "Error al ordenar", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        ShowOutcome(_last, desc, kind, ties);
        if (visualize)
        {
            PrepareAnimator();
            _anim?.FastForward();     // muestra el árbol y las barras ya terminados
            bars.Invalidate();
            tree.Invalidate();
        }
        SetBusy(false);
    }

    private void ShowOutcome(SortOutcome o, bool desc, TreeKind kind, TiePlacement ties)
    {
        var s = o.Stats;
        int n = o.Count;
        int ideal = n == 0 ? 0 : (int)Math.Floor(Math.Log2(n)) + 1;
        bool degenerate = s.Altura > 2 * ideal + 2;

        cTiempo.Set($"{s.Ms:0.###} ms", $"{s.Ticks:N0} ticks", Theme.Text);
        cComp.Set(s.Comparaciones.ToString("N0"), n > 1 ? $"n·log₂n ≈ {n * Math.Log2(n):N0}" : "");
        cMov.Set(s.Movimientos.ToString("N0"), "0 intercambios");
        cRot.Set(s.Rotaciones.ToString("N0"), kind == TreeKind.Avl ? "se balancea solo" : "BST simple: no rota");
        cAlt.Set(s.Altura.ToString("N0"), $"mínima posible: {ideal}", degenerate ? Theme.Red : Theme.Green);

        if (!o.HasTies) cEst.Set("Sin empates", "no hay datos iguales", Theme.Muted);
        else if (o.Stable) cEst.Set("Estable ✓", "iguales en orden de llegada", Theme.Green);
        else cEst.Set("No estable ✗", "los iguales se invirtieron", Theme.Red);

        var rows = o.Rows;
        FillList(lstSort, rows);
        lblSort.Text = $"ORDENADA  ·  {(desc ? "descendente ↓" : "ascendente ↑")}   ·   #n = posición original";
        UpdateAnalysis(o, desc, kind, ties);

        Status(o.Correct
            ? $"Ordenado correctamente ✓  ·  {s.Comparaciones:N0} comparaciones  ·  {s.Ms:0.###} ms  ·  árbol de altura {s.Altura}" +
              (degenerate ? "  ·  ¡el árbol degeneró!" : "")
            : "¡La salida NO quedó ordenada!");
    }

    private void FillList(ListBox lb, List<RowItem> rows)
    {
        lb.BeginUpdate();
        lb.Items.Clear();
        int take = Math.Min(rows.Count, MaxList);
        for (int i = 0; i < take; i++) lb.Items.Add(rows[i]);
        if (rows.Count > take) lb.Items.Add(new RowItem { Text = $"… y {rows.Count - take:N0} más", OrigIndex = -1 });
        lb.EndUpdate();
    }

    // ---------------------------------------------------------------- animación

    private void StartAnimation()
    {
        if (_busy || _session.Count == 0) return;
        if (_session.Count > MaxAnim)
        {
            Status($"La animación paso a paso se limita a {MaxAnim} datos. Reduce n o usa «Ordenar» (dibuja el resultado hasta {MaxViz}).");
            return;
        }
        // si ya había avanzado o terminó, se empieza de cero
        if (_anim is null || _anim.Finished || _anim.State.Phase != VizPhase.Idle)
        {
            ResetResults();
            PrepareAnimator();
        }
        btnPausa.Text = "Pausa";
        btnPausa.Enabled = true;
        _timer.Interval = DelayByLevel[slider.Value - 1];
        _timer.Start();
    }

    private void TogglePause()
    {
        if (_anim is null || _anim.Finished) return;
        if (_timer.Enabled) { _timer.Stop(); btnPausa.Text = "Continuar"; }
        else { _timer.Start(); btnPausa.Text = "Pausa"; }
    }

    private void StopAnimation()
    {
        _timer.Stop();
        btnPausa.Text = "Pausa";
    }

    private async void OnAnimTick()
    {
        if (_anim is null) { _timer.Stop(); return; }
        _anim.Step();

        var st = _anim.Stats;
        cTiempo.Set("—", "animando…");
        cComp.Set(st.Comparaciones.ToString("N0"), "");
        cMov.Set(st.Movimientos.ToString("N0"), "");
        cRot.Set(st.Rotaciones.ToString("N0"), "");
        cAlt.Set(_anim.Height.ToString("N0"), "");
        cEst.Set("…", "");
        Status(_anim.State.Message);
        bars.Invalidate();
        tree.Invalidate();

        if (_anim.Finished)
        {
            _timer.Stop();
            btnPausa.Text = "Pausa";
            await SortAsync(visualize: false);   // rellena listas, tiempo real y estabilidad
        }
    }

    // ---------------------------------------------------------------- CSV

    private void LoadCsvDialog()
    {
        if (_busy) return;
        using var dlg = new OpenFileDialog
        {
            Title = "Cargar datos",
            Filter = "Archivos CSV / TXT|*.csv;*.txt|Todos los archivos|*.*"
        };
        string samples = Path.Combine(AppContext.BaseDirectory, "datos_ejemplo");
        if (Directory.Exists(samples)) dlg.InitialDirectory = samples;
        if (dlg.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            StopAnimation();
            _session.LoadCsv(dlg.FileName);
            _loading = true;
            numN.Value = Math.Clamp(_session.Count, (int)numN.Minimum, (int)numN.Maximum);
            _loading = false;
            AfterDataChanged($"Cargado «{Path.GetFileName(dlg.FileName)}» · {_session.Count:N0} datos ({cmbTipo.Text}).");
        }
        catch (Exception ex)
        {
            _loading = false;
            MessageBox.Show(this, ex.Message + "\n\nRevisa que el tipo de dato elegido coincida con el contenido del archivo.",
                            "No se pudo cargar el CSV", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void ExportCsvDialog()
    {
        if (_last is null) { Status("Primero ordena los datos para poder exportar el resultado."); return; }
        using var dlg = new SaveFileDialog { Title = "Guardar resultado", Filter = "CSV|*.csv", FileName = "resultado_treesort.csv" };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            _session.ExportLastCsv(dlg.FileName);
            Status($"Resultado guardado en {dlg.FileName}");
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "No se pudo guardar", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    // ---------------------------------------------------------------- análisis (pestaña 3)

    private void UpdateAnalysis(SortOutcome? o = null, bool desc = false, TreeKind kind = TreeKind.BstSimple, TiePlacement ties = TiePlacement.Right)
    {
        rtb.Clear();
        Heading("ESTA EJECUCIÓN");
        if (o is null)
        {
            Body("Pulsa «Ordenar» (o «Animar») para ver aquí el análisis de la ejecución: comparaciones reales contra la teoría, " +
                 "altura del árbol y si se conservó la estabilidad.\n\n", Theme.Muted);
        }
        else
        {
            var s = o.Stats;
            int n = o.Count;
            int ideal = n == 0 ? 0 : (int)Math.Floor(Math.Log2(n)) + 1;
            double nlogn = n > 1 ? n * Math.Log2(n) : 0;
            double quad = n * (n - 1) / 2.0;
            bool degenerate = s.Altura > 2 * ideal + 2;

            Body($"n = {n:N0}   ·   {(kind == TreeKind.Avl ? "AVL" : "BST simple")}   ·   {(desc ? "descendente" : "ascendente")}   ·   " +
                 $"iguales a la {(ties == TiePlacement.Right ? "derecha" : "izquierda")}\n\n", Theme.Text, bold: true);
            Line("Comparaciones reales", $"{s.Comparaciones:N0}");
            Line("Referencia n·log₂n", $"{nlogn:N0}");
            Line("Referencia n(n−1)/2", $"{quad:N0}");
            Line("Altura del árbol", $"{s.Altura:N0}   (mínima posible: {ideal})");
            Line("Rotaciones", $"{s.Rotaciones:N0}");
            Line("Tiempo", $"{s.Ms:0.###} ms   ({s.Ticks:N0} ticks)");
            Body("\n", Theme.Text);

            if (degenerate)
                Body($"▶ El árbol DEGENERÓ (altura {s.Altura:N0} de {n:N0} nodos): con esta entrada Tree Sort cae en O(n²). " +
                     "Es lo que pasa con un BST simple cuando los datos ya vienen ordenados; con AVL se evita.\n\n", Theme.Red, bold: true);
            else
                Body($"▶ Árbol bajo (altura {s.Altura:N0}, mínima posible {ideal}): el comportamiento es O(n log n).\n\n", Theme.Green, bold: true);

            if (o.HasTies)
                Body(o.Stable
                    ? "▶ Hay datos iguales y conservaron su orden de llegada: el algoritmo fue ESTABLE.\n\n"
                    : "▶ Hay datos iguales y su orden de llegada se invirtió: el algoritmo NO fue estable (iguales a la izquierda).\n\n",
                    o.Stable ? Theme.Green : Theme.Red, bold: true);
        }

        Heading("COMPLEJIDAD DE TREE SORT");
        Line("Mejor caso  Ω", "n log n   ·   el árbol queda balanceado (la entrada trae la mediana primero)");
        Line("Caso promedio  Θ", "n log n   ·   datos aleatorios: altura ≈ 2·ln n");
        Line("Peor caso  O", "n²   ·   BST simple con datos ya ordenados (el árbol es una lista)  ·  AVL: n log n");
        Line("Espacio", "O(n)   ·   un nodo por dato; el recorrido InOrden usa una pila de tamaño h");
        Body("\n", Theme.Text);

        Heading("PROPIEDADES");
        Line("In situ", "No  (necesita un nodo nuevo por cada dato)");
        Line("Estable", "Sí, si los iguales se insertan a la derecha  (también con AVL)");
        Line("Recursivo / iterativo", "Iterativo: ciclos y pila explícita, sin desbordar la pila de llamadas");
        Line("Tipo de algoritmo", "Por comparación  ·  por inserción en estructura  ·  en línea (online)");

        // columna de valores alineada con una tabulación (la fuente no es monoespaciada)
        rtb.SelectAll();
        rtb.SelectionTabs = new[] { 230 };
        rtb.SelectionStart = 0;
        rtb.SelectionLength = 0;
        rtb.ScrollToCaret();
    }

    private void Heading(string text)
    {
        AppendRt(text + "\n", Theme.Accent, Theme.Caption);
        AppendRt("", Theme.Text, Theme.Body);
    }

    private void Body(string text, Color color, bool bold = false) =>
        AppendRt(text, color, bold ? Theme.BodyBold : Theme.Body);

    private void Line(string key, string value)
    {
        AppendRt(key + "\t", Theme.Muted, Theme.Body);
        AppendRt(value + "\n", Theme.Text, Theme.Body);
    }

    private void AppendRt(string text, Color color, Font font)
    {
        rtb.SelectionStart = rtb.TextLength;
        rtb.SelectionLength = 0;
        rtb.SelectionColor = color;
        rtb.SelectionFont = font;
        rtb.AppendText(text);
    }

    // ---------------------------------------------------------------- varios

    private void SetBusy(bool busy)
    {
        _busy = busy;
        foreach (Control c in new Control[] { btnGenerar, btnCsv, btnOrdenar, btnAnimar, btnReiniciar, btnExportar, cmbTipo, cmbEscenario, numN })
            c.Enabled = !busy;
        UseWaitCursor = busy;
    }

    private void Status(string text) => lblStatus.Text = text;
}
