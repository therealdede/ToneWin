using System.ComponentModel;
using ToneWin.Windows.Models;
using ToneWin.Windows.Services;

namespace ToneWin.Windows;

public sealed class MainForm : Form
{
    private readonly ToneCatalogService _toneCatalogService = new();
    private readonly TonePlaybackService _tonePlaybackService = new();
    private readonly BindingList<ToneSequence> _sequences = new();
    private readonly BindingSource _sequenceBindingSource = new();

    private ToneCatalog _catalog = ToneCatalog.Empty;
    private List<ToneDefinition> _activeTones = [];

    private readonly CheckBox _useTdmaCheckBox = new()
    {
        AutoSize = true,
        Text = "Use TDMA-compatible tone set"
    };

    private readonly Label _catalogSummaryLabel = new()
    {
        AutoSize = true
    };

    private readonly Label _statusLabel = new()
    {
        AutoSize = true,
        ForeColor = Color.Firebrick
    };

    private readonly NumericUpDown _toneADurationInput = CreateTimingInput(1000);
    private readonly NumericUpDown _gapAfterToneAInput = CreateTimingInput(1000);
    private readonly NumericUpDown _toneBDurationInput = CreateTimingInput(3000);
    private readonly NumericUpDown _gapAfterPairInput = CreateTimingInput(750);

    private readonly DataGridView _sequenceGrid = new()
    {
        AutoGenerateColumns = false,
        AllowUserToAddRows = false,
        AllowUserToDeleteRows = false,
        AllowUserToResizeRows = false,
        BackgroundColor = SystemColors.Window,
        BorderStyle = BorderStyle.FixedSingle,
        Dock = DockStyle.Fill,
        MultiSelect = false,
        RowHeadersVisible = false,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
    };

    private readonly DataGridViewTextBoxColumn _orderColumn = new()
    {
        DataPropertyName = nameof(ToneSequence.Order),
        FillWeight = 20,
        HeaderText = "#",
        ReadOnly = true
    };

    private readonly DataGridViewComboBoxColumn _toneAColumn = new()
    {
        DataPropertyName = nameof(ToneSequence.FirstToneId),
        DisplayStyle = DataGridViewComboBoxDisplayStyle.DropDownButton,
        FillWeight = 120,
        HeaderText = "Tone A"
    };

    private readonly DataGridViewComboBoxColumn _toneBColumn = new()
    {
        DataPropertyName = nameof(ToneSequence.SecondToneId),
        DisplayStyle = DataGridViewComboBoxDisplayStyle.DropDownButton,
        FillWeight = 120,
        HeaderText = "Tone B"
    };

    private readonly Button _addSequenceButton = new()
    {
        AutoSize = true,
        Text = "Add Sequence"
    };

    private readonly Button _removeSequenceButton = new()
    {
        AutoSize = true,
        Text = "Remove Selected"
    };

    private readonly Button _playButton = new()
    {
        AutoSize = true,
        Text = "Play All"
    };

    private readonly Button _stopButton = new()
    {
        AutoSize = true,
        Text = "Stop"
    };

    public MainForm()
    {
        Text = "ToneWin";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(960, 640);
        Size = new Size(1080, 720);

        _sequenceBindingSource.DataSource = _sequences;

        BuildLayout();
        WireEvents();
        ConfigureSequenceGrid();
        LoadBundledCatalog(initialLoad: true);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _tonePlaybackService.Dispose();
        }

        base.Dispose(disposing);
    }

    private static NumericUpDown CreateTimingInput(int defaultValue)
    {
        return new NumericUpDown
        {
            Minimum = 0,
            Maximum = 30000,
            Value = defaultValue,
            ThousandsSeparator = true,
            Width = 120
        };
    }

    private void BuildLayout()
    {
        Font = new Font("Segoe UI", 10F, FontStyle.Regular, GraphicsUnit.Point);

        Label titleLabel = new()
        {
            AutoSize = true,
            Font = new Font(Font, FontStyle.Bold),
            Text = "ToneWin"
        };
        titleLabel.Font = new Font(titleLabel.Font.FontFamily, 18F, FontStyle.Bold);

        Label subtitleLabel = new()
        {
            AutoSize = true,
            ForeColor = Color.DimGray,
            Text = "Build and play one or more QCII-style two-tone sequences."
        };

        FlowLayoutPanel catalogRow = new()
        {
            AutoSize = true,
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true
        };
        catalogRow.Controls.Add(_useTdmaCheckBox);

        FlowLayoutPanel summaryRow = new()
        {
            AutoSize = true,
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false
        };
        summaryRow.Controls.Add(_catalogSummaryLabel);

        GroupBox timingGroup = new()
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(12),
            Text = "Timing (milliseconds)"
        };

        TableLayoutPanel timingTable = new()
        {
            AutoSize = true,
            ColumnCount = 4,
            Dock = DockStyle.Top
        };
        timingTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        timingTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        timingTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        timingTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));

        timingTable.Controls.Add(CreateTimingPanel("Tone A", _toneADurationInput), 0, 0);
        timingTable.Controls.Add(CreateTimingPanel("A-B gap", _gapAfterToneAInput), 1, 0);
        timingTable.Controls.Add(CreateTimingPanel("Tone B", _toneBDurationInput), 2, 0);
        timingTable.Controls.Add(CreateTimingPanel("Pair gap", _gapAfterPairInput), 3, 0);
        timingGroup.Controls.Add(timingTable);

        GroupBox sequencesGroup = new()
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(12),
            Text = "Sequences"
        };

        TableLayoutPanel sequencesLayout = new()
        {
            ColumnCount = 1,
            Dock = DockStyle.Fill,
            RowCount = 2
        };
        sequencesLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        sequencesLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        sequencesLayout.Controls.Add(_sequenceGrid, 0, 0);

        FlowLayoutPanel sequenceButtonRow = new()
        {
            AutoSize = true,
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true
        };
        sequenceButtonRow.Controls.Add(_addSequenceButton);
        sequenceButtonRow.Controls.Add(_removeSequenceButton);
        sequencesLayout.Controls.Add(sequenceButtonRow, 0, 1);
        sequencesGroup.Controls.Add(sequencesLayout);

        FlowLayoutPanel actionRow = new()
        {
            AutoSize = true,
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true
        };
        actionRow.Controls.Add(_playButton);
        actionRow.Controls.Add(_stopButton);

        TableLayoutPanel root = new()
        {
            ColumnCount = 1,
            Dock = DockStyle.Fill,
            Padding = new Padding(20),
            RowCount = 7
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        root.Controls.Add(titleLabel, 0, 0);
        root.Controls.Add(subtitleLabel, 0, 1);
        root.Controls.Add(catalogRow, 0, 2);
        root.Controls.Add(summaryRow, 0, 3);
        root.Controls.Add(timingGroup, 0, 4);
        root.Controls.Add(sequencesGroup, 0, 5);
        root.Controls.Add(actionRow, 0, 6);

        TableLayoutPanel shell = new()
        {
            ColumnCount = 1,
            Dock = DockStyle.Fill,
            RowCount = 2
        };
        shell.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        shell.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        shell.Controls.Add(root, 0, 0);
        shell.Controls.Add(_statusLabel, 0, 1);

        Controls.Add(shell);
    }

    private static Control CreateTimingPanel(string labelText, Control input)
    {
        TableLayoutPanel panel = new()
        {
            AutoSize = true,
            ColumnCount = 1,
            Dock = DockStyle.Fill,
            RowCount = 2
        };

        panel.Controls.Add(new Label
        {
            AutoSize = true,
            ForeColor = Color.DimGray,
            Text = labelText
        }, 0, 0);

        panel.Controls.Add(input, 0, 1);
        return panel;
    }

    private void ConfigureSequenceGrid()
    {
        _toneAColumn.DisplayMember = nameof(ToneOption.Label);
        _toneAColumn.ValueMember = nameof(ToneOption.Id);
        _toneBColumn.DisplayMember = nameof(ToneOption.Label);
        _toneBColumn.ValueMember = nameof(ToneOption.Id);

        _sequenceGrid.Columns.AddRange(_orderColumn, _toneAColumn, _toneBColumn);
        _sequenceGrid.DataSource = _sequenceBindingSource;
        _sequenceGrid.DataError += (_, _) => { };
    }

    private void WireEvents()
    {
        _useTdmaCheckBox.CheckedChanged += (_, _) => ApplyActiveToneSet();
        _addSequenceButton.Click += (_, _) => AddSequence();
        _removeSequenceButton.Click += (_, _) => RemoveSelectedSequence();
        _playButton.Click += (_, _) => PlaySequences();
        _stopButton.Click += (_, _) =>
        {
            _tonePlaybackService.Stop();
            SetStatus("Playback stopped.", Color.DimGray);
        };
        _tonePlaybackService.PlaybackStateChanged += TonePlaybackServiceOnPlaybackStateChanged;
    }

    private void TonePlaybackServiceOnPlaybackStateChanged(object? sender, bool isPlaying)
    {
        if (IsDisposed)
        {
            return;
        }

        if (InvokeRequired)
        {
            BeginInvoke(new Action(() => TonePlaybackServiceOnPlaybackStateChanged(sender, isPlaying)));
            return;
        }

        if (!isPlaying)
        {
            SetStatus("Ready.", Color.DimGray);
        }

        UpdateUiState();
    }

    private void LoadBundledCatalog(bool initialLoad)
    {
        try
        {
            _catalog = _toneCatalogService.LoadBundledCatalog();
            ApplyActiveToneSet();

            if (initialLoad)
            {
                SetStatus("Ready.", Color.DimGray);
            }
            else
            {
                SetStatus("Bundled tone catalog loaded.", Color.DimGray);
            }
        }
        catch (Exception ex)
        {
            _catalog = ToneCatalog.Empty;
            ApplyActiveToneSet();
            SetStatus($"Unable to load the bundled tone catalog: {ex.Message}", Color.Firebrick);
        }
    }

    private void ApplyActiveToneSet()
    {
        _activeTones = _catalog.GetTones(_useTdmaCheckBox.Checked).ToList();

        List<ToneOption> options = _activeTones
            .Select(tone => new ToneOption(tone.Id, tone.Label))
            .ToList();

        _toneAColumn.DataSource = options;
        _toneBColumn.DataSource = options.ToList();

        RepairSequenceSelections();
        _catalogSummaryLabel.Text = $"{(_useTdmaCheckBox.Checked ? "TDMA" : "FDMA")} tone set - {_activeTones.Count} tones loaded";
        UpdateUiState();
    }

    private void AddSequence()
    {
        if (_activeTones.Count == 0)
        {
            SetStatus("Load a tone catalog before adding sequences.", Color.Firebrick);
            return;
        }

        _sequences.Add(CreateDefaultSequence());
        ReindexSequences();
        _sequenceBindingSource.ResetBindings(false);
        UpdateUiState();
    }

    private void RemoveSelectedSequence()
    {
        if (_sequenceGrid.CurrentRow?.DataBoundItem is not ToneSequence sequence)
        {
            return;
        }

        _sequences.Remove(sequence);
        ReindexSequences();

        if (_sequences.Count == 0 && _activeTones.Count > 0)
        {
            _sequences.Add(CreateDefaultSequence());
            ReindexSequences();
        }

        _sequenceBindingSource.ResetBindings(false);
        UpdateUiState();
    }

    private void RepairSequenceSelections()
    {
        if (_activeTones.Count == 0)
        {
            _sequences.Clear();
            _sequenceBindingSource.ResetBindings(false);
            UpdateUiState();
            return;
        }

        if (_sequences.Count == 0)
        {
            _sequences.Add(CreateDefaultSequence());
        }

        HashSet<string> availableIds = _activeTones.Select(tone => tone.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        string firstFallback = _activeTones[0].Id;
        string secondFallback = _activeTones[Math.Min(1, _activeTones.Count - 1)].Id;

        foreach (ToneSequence sequence in _sequences)
        {
            if (!availableIds.Contains(sequence.FirstToneId))
            {
                sequence.FirstToneId = firstFallback;
            }

            if (!availableIds.Contains(sequence.SecondToneId))
            {
                sequence.SecondToneId = secondFallback;
            }
        }

        ReindexSequences();
        _sequenceBindingSource.ResetBindings(false);
    }

    private ToneSequence CreateDefaultSequence()
    {
        string firstId = _activeTones.First().Id;
        string secondId = _activeTones.Skip(1).FirstOrDefault()?.Id ?? firstId;

        return new ToneSequence
        {
            FirstToneId = firstId,
            SecondToneId = secondId
        };
    }

    private void ReindexSequences()
    {
        for (int index = 0; index < _sequences.Count; index++)
        {
            _sequences[index].Order = index + 1;
        }
    }

    private void PlaySequences()
    {
        try
        {
            _tonePlaybackService.Play(_sequences.ToList(), _activeTones, ReadTimings());
            SetStatus($"Playing {_sequences.Count} sequence(s).", Color.DimGray);
            UpdateUiState();
        }
        catch (Exception ex)
        {
            SetStatus(ex.Message, Color.Firebrick);
        }
    }

    private PlaybackTimings ReadTimings()
    {
        return new PlaybackTimings
        {
            ToneADurationMs = (int)_toneADurationInput.Value,
            ToneBDurationMs = (int)_toneBDurationInput.Value,
            GapAfterToneAMs = (int)_gapAfterToneAInput.Value,
            GapAfterPairMs = (int)_gapAfterPairInput.Value
        };
    }

    private void UpdateUiState()
    {
        bool hasTones = _activeTones.Count > 0;
        bool isPlaying = _tonePlaybackService.IsPlaying;

        _addSequenceButton.Enabled = hasTones && !isPlaying;
        _removeSequenceButton.Enabled = hasTones && !isPlaying && _sequences.Count > 0;
        _playButton.Enabled = hasTones && _sequences.Count > 0 && !isPlaying;
        _stopButton.Enabled = isPlaying;
        _sequenceGrid.Enabled = hasTones && !isPlaying;
        _useTdmaCheckBox.Enabled = !isPlaying;
    }

    private void SetStatus(string text, Color color)
    {
        _statusLabel.Text = text;
        _statusLabel.ForeColor = color;
    }

    private sealed record ToneOption(string Id, string Label);
}
