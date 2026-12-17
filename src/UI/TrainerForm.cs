using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;
using R3Trainer.Core;
using R3Trainer.Rance3;

namespace R3Trainer.UI
{
    internal sealed class TrainerForm : Form
    {
        private readonly Timer processTimer;
        private readonly Dictionary<R3CharacterId, R3CharacterDraft> characterDrafts =
            new Dictionary<R3CharacterId, R3CharacterDraft>();

        private TextBox txtGameDir;
        private Button btnBrowse;
        private Button btnRefresh;
        private Label lblProcess;
        private ComboBox cboSlots;
        private Button btnLoadSlot;
        private Label lblSlotInfo;
        private NumericUpDown numMoney;
        private NumericUpDown numHealingHerb;
        private ComboBox cboCharacter;
        private Label lblCharacterMax;
        private Label lblCharLevel;
        private Label lblCharExp;
        private Label lblCharHp;
        private Label lblCharSp;
        private NumericUpDown numCharLevel;
        private NumericUpDown numCharExp;
        private NumericUpDown numCharHp;
        private NumericUpDown numCharSp;
        private NumericUpDown numTargetLevel;
        private Label lblCharacterRule;
        private Label lblGrowthMessage;
        private Button btnLevelUp;
        private Button btnLevelTo;
        private Button btnFillExp;
        private ListView listVars;
        private TextBox txtVarFilter;
        private Label lblPending;
        private Button btnReset;
        private Button btnRestore;
        private Button btnSave;
        private Label statusLabel;

        private bool updatingControls;
        private R3CharacterId? displayedCharacterId;
        private List<R3SlotInfo> slots = new List<R3SlotInfo>();
        private string currentPath;
        private byte[] loadedBytes;
        private R3LoadedValues loadedValues;
        private List<KeyValuePair<int, ushort>> currentVariables =
            new List<KeyValuePair<int, ushort>>();

        public TrainerForm()
        {
            SuspendLayout();
            DpiLayout.PrepareForm(this);
            Text = "兰斯3 原版存档修改器 v0.2.0（内部开发版）";
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(900, 650);
            MinimumSize = new Size(860, 620);
            Font = new Font("Microsoft YaHei UI", 9F);

            BuildInterface();
            ResumeLayout(false);
            PerformLayout();

            processTimer = new Timer();
            processTimer.Interval = 1000;
            processTimer.Tick += ProcessTimer_Tick;
            Load += delegate { DpiLayout.ApplyToForm(this); };
            Shown += delegate { processTimer.Start(); UpdateProcessState(); };
            FormClosed += delegate
            {
                processTimer.Stop();
                processTimer.Dispose();
            };
            UpdateProcessState();
            UpdatePendingState();
        }

        private void BuildInterface()
        {
            TableLayoutPanel shell = new TableLayoutPanel();
            shell.Dock = DockStyle.Fill;
            shell.ColumnCount = 1;
            shell.RowCount = 3;
            shell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 158F));
            shell.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 64F));
            Controls.Add(shell);

            TableLayoutPanel top = new TableLayoutPanel();
            top.Dock = DockStyle.Fill;
            top.Margin = new Padding(0);
            top.Padding = new Padding(12, 0, 12, 0);
            top.ColumnCount = 4;
            top.RowCount = 5;
            top.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            top.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
            top.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
            top.RowStyles.Add(new RowStyle(SizeType.Absolute, 26F));
            top.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            top.RowStyles.Add(new RowStyle(SizeType.Absolute, 28F));
            shell.Controls.Add(top, 0, 0);

            Label title = new Label();
            title.Text = "兰斯3 原版存档修改器";
            title.Font = new Font(Font.FontFamily, 13F, FontStyle.Bold);
            title.AutoSize = true;
            title.Anchor = AnchorStyles.Left;
            top.Controls.Add(title, 0, 0);
            top.SetColumnSpan(title, 4);

            Label dirLabel = new Label();
            dirLabel.Text = "游戏目录";
            dirLabel.AutoSize = true;
            dirLabel.Anchor = AnchorStyles.Left;
            dirLabel.Margin = new Padding(3, 0, 8, 0);
            top.Controls.Add(dirLabel, 0, 1);

            txtGameDir = new TextBox();
            txtGameDir.Dock = DockStyle.Fill;
            txtGameDir.Margin = new Padding(8, 5, 10, 5);
            top.Controls.Add(txtGameDir, 1, 1);

            btnBrowse = new Button();
            btnBrowse.Text = "选择目录…";
            btnBrowse.Width = 92;
            btnBrowse.Height = 28;
            btnBrowse.Anchor = AnchorStyles.Left;
            btnBrowse.Margin = new Padding(3, 3, 6, 3);
            btnBrowse.Click += Browse_Click;
            top.Controls.Add(btnBrowse, 2, 1);

            btnRefresh = new Button();
            btnRefresh.Text = "扫描槽位";
            btnRefresh.Width = 88;
            btnRefresh.Height = 28;
            btnRefresh.Anchor = AnchorStyles.Left;
            btnRefresh.Margin = new Padding(3, 3, 3, 3);
            btnRefresh.Click += Refresh_Click;
            top.Controls.Add(btnRefresh, 3, 1);

            lblProcess = new Label();
            lblProcess.AutoSize = true;
            lblProcess.Anchor = AnchorStyles.Left;
            top.Controls.Add(lblProcess, 0, 2);
            top.SetColumnSpan(lblProcess, 4);

            Label slotLabel = new Label();
            slotLabel.Text = "存档槽位";
            slotLabel.AutoSize = true;
            slotLabel.Anchor = AnchorStyles.Left;
            slotLabel.Margin = new Padding(3, 0, 8, 0);
            top.Controls.Add(slotLabel, 0, 3);

            cboSlots = new ComboBox();
            cboSlots.DropDownStyle = ComboBoxStyle.DropDownList;
            cboSlots.Dock = DockStyle.Fill;
            cboSlots.Margin = new Padding(8, 5, 10, 5);
            cboSlots.SelectedIndexChanged += Slots_SelectedIndexChanged;
            top.Controls.Add(cboSlots, 1, 3);
            top.SetColumnSpan(cboSlots, 2);

            btnLoadSlot = new Button();
            btnLoadSlot.Text = "重新加载";
            btnLoadSlot.Width = 102;
            btnLoadSlot.Height = 28;
            btnLoadSlot.Anchor = AnchorStyles.Left;
            btnLoadSlot.Margin = new Padding(3, 3, 3, 3);
            btnLoadSlot.Click += LoadSlot_Click;
            top.Controls.Add(btnLoadSlot, 3, 3);

            lblSlotInfo = new Label();
            lblSlotInfo.AutoSize = true;
            lblSlotInfo.Anchor = AnchorStyles.Left;
            lblSlotInfo.Margin = new Padding(8, 4, 3, 0);
            top.Controls.Add(lblSlotInfo, 0, 4);
            top.SetColumnSpan(lblSlotInfo, 4);

            TabControl tabs = new TabControl();
            tabs.Dock = DockStyle.Fill;
            shell.Controls.Add(tabs, 0, 1);

            BuildBasicPage(tabs);
            BuildCharacterPage(tabs);
            BuildVariablesPage(tabs);

            TableLayoutPanel bottom = new TableLayoutPanel();
            bottom.Dock = DockStyle.Fill;
            bottom.Margin = new Padding(0);
            bottom.Padding = new Padding(12, 7, 12, 7);
            bottom.ColumnCount = 2;
            bottom.RowCount = 2;
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 350F));
            bottom.RowStyles.Add(new RowStyle(SizeType.Absolute, 25F));
            bottom.RowStyles.Add(new RowStyle(SizeType.Absolute, 25F));
            shell.Controls.Add(bottom, 0, 2);

            lblPending = new Label();
            lblPending.AutoSize = true;
            lblPending.Anchor = AnchorStyles.Left;
            bottom.Controls.Add(lblPending, 0, 0);

            statusLabel = new Label();
            statusLabel.AutoSize = true;
            statusLabel.Anchor = AnchorStyles.Left;
            bottom.Controls.Add(statusLabel, 0, 1);

            FlowLayoutPanel actions = new FlowLayoutPanel();
            actions.Dock = DockStyle.Fill;
            actions.Margin = new Padding(0);
            actions.Padding = new Padding(0, 5, 0, 0);
            actions.FlowDirection = FlowDirection.RightToLeft;
            actions.WrapContents = false;
            bottom.Controls.Add(actions, 1, 0);
            bottom.SetRowSpan(actions, 2);

            btnSave = new Button();
            btnSave.Text = "保存修改…";
            btnSave.Width = 108;
            btnSave.Height = 30;
            btnSave.Click += Save_Click;
            actions.Controls.Add(btnSave);

            btnRestore = new Button();
            btnRestore.Text = "从 .bak 恢复";
            btnRestore.Width = 116;
            btnRestore.Height = 30;
            btnRestore.Click += Restore_Click;
            actions.Controls.Add(btnRestore);

            btnReset = new Button();
            btnReset.Text = "还原字段";
            btnReset.Width = 100;
            btnReset.Height = 30;
            btnReset.Click += Reset_Click;
            actions.Controls.Add(btnReset);
        }

        private void BuildBasicPage(TabControl tabs)
        {
            TabPage basicPage = new TabPage("基础修改");
            basicPage.Padding = new Padding(14);
            tabs.TabPages.Add(basicPage);

            TableLayoutPanel fields = new TableLayoutPanel();
            fields.Dock = DockStyle.Fill;
            fields.Padding = new Padding(12);
            fields.ColumnCount = 3;
            fields.RowCount = 5;
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 250F));
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 180F));
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 52F));
            fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));
            fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));
            fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 58F));
            fields.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            basicPage.Controls.Add(fields);

            Label intro = new Label();
            intro.Dock = DockStyle.Fill;
            intro.TextAlign = ContentAlignment.MiddleLeft;
            intro.Text = "v0.2.0：基础页保留金钱与世色癌；角色等级、经验、HP/SP 和成长助手位于“角色与成长”页。";
            fields.Controls.Add(intro, 0, 0);
            fields.SetColumnSpan(intro, 3);

            AddNumericField(fields, 1, "金钱（VAR93）", "建议 0–60000", out numMoney);
            AddNumericField(fields, 2, "世色癌数量（VAR190）", "商店在数量 >30 时停止出售", out numHealingHerb);

            Label bounds = new Label();
            bounds.Dock = DockStyle.Fill;
            bounds.TextAlign = ContentAlignment.MiddleLeft;
            bounds.Text = "原始存储范围均为 0–65535，不会静默截断；所有改动统一预览、校验、生成 .bak 后写盘。";
            fields.Controls.Add(bounds, 0, 3);
            fields.SetColumnSpan(bounds, 3);
        }

        private void BuildCharacterPage(TabControl tabs)
        {
            TabPage characterPage = new TabPage("角色与成长");
            characterPage.Padding = new Padding(10);
            tabs.TabPages.Add(characterPage);

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.Padding = new Padding(10);
            layout.ColumnCount = 1;
            layout.RowCount = 8;
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 88F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            characterPage.Controls.Add(layout);

            TableLayoutPanel selectorRow = new TableLayoutPanel();
            selectorRow.Dock = DockStyle.Fill;
            selectorRow.Margin = new Padding(0);
            selectorRow.ColumnCount = 2;
            selectorRow.RowCount = 1;
            selectorRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            selectorRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            selectorRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.Controls.Add(selectorRow, 0, 0);

            Label characterLabel = new Label();
            characterLabel.Text = "角色";
            characterLabel.AutoSize = true;
            characterLabel.Anchor = AnchorStyles.Left;
            characterLabel.Margin = new Padding(3, 0, 10, 0);
            selectorRow.Controls.Add(characterLabel, 0, 0);

            cboCharacter = new ComboBox();
            cboCharacter.DropDownStyle = ComboBoxStyle.DropDownList;
            cboCharacter.Dock = DockStyle.Fill;
            cboCharacter.Margin = new Padding(0, 5, 12, 5);
            cboCharacter.SelectedIndexChanged += Character_SelectedIndexChanged;
            selectorRow.Controls.Add(cboCharacter, 1, 0);

            lblCharacterMax = new Label();
            lblCharacterMax.Dock = DockStyle.Fill;
            lblCharacterMax.TextAlign = ContentAlignment.MiddleLeft;
            lblCharacterMax.Margin = new Padding(3, 0, 3, 0);
            layout.Controls.Add(lblCharacterMax, 0, 1);

            TableLayoutPanel editor = new TableLayoutPanel();
            editor.Dock = DockStyle.Fill;
            editor.Margin = new Padding(0);
            editor.ColumnCount = 4;
            editor.RowCount = 2;
            editor.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 172F));
            editor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            editor.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 172F));
            editor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            editor.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
            editor.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
            layout.Controls.Add(editor, 0, 2);

            AddCharacterNumericField(
                editor, 0, 0, "等级", out lblCharLevel, out numCharLevel);
            AddCharacterNumericField(
                editor, 0, 2, "经验", out lblCharExp, out numCharExp);
            AddCharacterNumericField(
                editor, 1, 0, "当前 HP", out lblCharHp, out numCharHp);
            AddCharacterNumericField(
                editor, 1, 2, "当前 SP", out lblCharSp, out numCharSp);

            lblCharacterRule = new Label();
            lblCharacterRule.Dock = DockStyle.Fill;
            lblCharacterRule.TextAlign = ContentAlignment.MiddleLeft;
            lblCharacterRule.Margin = new Padding(3, 0, 3, 0);
            layout.Controls.Add(lblCharacterRule, 0, 3);

            Label helperTitle = new Label();
            helperTitle.Dock = DockStyle.Fill;
            helperTitle.TextAlign = ContentAlignment.MiddleLeft;
            helperTitle.Text = "成长助手（只填入待保存草稿，仍走统一预览和写盘流程）";
            layout.Controls.Add(helperTitle, 0, 4);

            TableLayoutPanel helperRow = new TableLayoutPanel();
            helperRow.Dock = DockStyle.Fill;
            helperRow.Margin = new Padding(0);
            helperRow.ColumnCount = 6;
            helperRow.RowCount = 1;
            helperRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            helperRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 88F));
            helperRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            helperRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 106F));
            helperRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 122F));
            helperRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 142F));
            helperRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.Controls.Add(helperRow, 0, 5);

            Label targetLabel = new Label();
            targetLabel.Text = "目标等级";
            targetLabel.AutoSize = true;
            targetLabel.Anchor = AnchorStyles.Left;
            targetLabel.Margin = new Padding(3, 0, 8, 0);
            helperRow.Controls.Add(targetLabel, 0, 0);

            numTargetLevel = new NumericUpDown();
            numTargetLevel.Minimum = 0;
            numTargetLevel.Maximum = 65535;
            numTargetLevel.Value = 1;
            numTargetLevel.Dock = DockStyle.Fill;
            numTargetLevel.Margin = new Padding(0, 5, 8, 5);
            numTargetLevel.TextAlign = HorizontalAlignment.Right;
            helperRow.Controls.Add(numTargetLevel, 1, 0);

            btnLevelUp = new Button();
            btnLevelUp.Text = "升一级";
            btnLevelUp.Width = 100;
            btnLevelUp.Height = 30;
            btnLevelUp.Anchor = AnchorStyles.Left;
            btnLevelUp.Margin = new Padding(3, 4, 3, 4);
            btnLevelUp.Click += LevelUp_Click;
            helperRow.Controls.Add(btnLevelUp, 3, 0);

            btnLevelTo = new Button();
            btnLevelTo.Text = "升到目标等级";
            btnLevelTo.Width = 116;
            btnLevelTo.Height = 30;
            btnLevelTo.Anchor = AnchorStyles.Left;
            btnLevelTo.Margin = new Padding(3, 4, 3, 4);
            btnLevelTo.Click += LevelTo_Click;
            helperRow.Controls.Add(btnLevelTo, 4, 0);

            btnFillExp = new Button();
            btnFillExp.Text = "补足下一级经验";
            btnFillExp.Width = 136;
            btnFillExp.Height = 30;
            btnFillExp.Anchor = AnchorStyles.Left;
            btnFillExp.Margin = new Padding(3, 4, 3, 4);
            btnFillExp.Click += FillExperience_Click;
            helperRow.Controls.Add(btnFillExp, 5, 0);

            lblGrowthMessage = new Label();
            lblGrowthMessage.Dock = DockStyle.Fill;
            lblGrowthMessage.TextAlign = ContentAlignment.MiddleLeft;
            lblGrowthMessage.Text = "选择已入队角色后可使用成长助手。";
            layout.Controls.Add(lblGrowthMessage, 0, 6);

            Label roleNote = new Label();
            roleNote.Dock = DockStyle.Fill;
            roleNote.TextAlign = ContentAlignment.TopLeft;
            roleNote.Text = "未入队角色仍可手动编辑已存储字段，但成长助手禁用。";
            layout.Controls.Add(roleNote, 0, 7);
        }

        private void BuildVariablesPage(TabControl tabs)
        {
            TabPage varsPage = new TabPage("只读变量");
            varsPage.Padding = new Padding(8);
            tabs.TabPages.Add(varsPage);

            TableLayoutPanel varFilterPanel = new TableLayoutPanel();
            varFilterPanel.Dock = DockStyle.Top;
            varFilterPanel.Height = 38;
            varFilterPanel.ColumnCount = 2;
            varFilterPanel.RowCount = 1;
            varFilterPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            varFilterPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            varFilterPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            Label filterLabel = new Label();
            filterLabel.Text = "筛选";
            filterLabel.AutoSize = true;
            filterLabel.Anchor = AnchorStyles.Left;
            filterLabel.Margin = new Padding(3, 0, 10, 0);
            varFilterPanel.Controls.Add(filterLabel, 0, 0);

            txtVarFilter = new TextBox();
            txtVarFilter.Dock = DockStyle.Fill;
            txtVarFilter.Margin = new Padding(0, 6, 0, 6);
            txtVarFilter.TextChanged += VarFilter_Changed;
            varFilterPanel.Controls.Add(txtVarFilter, 1, 0);

            listVars = new ListView();
            listVars.Dock = DockStyle.Fill;
            listVars.View = View.Details;
            listVars.FullRowSelect = true;
            listVars.GridLines = true;
            listVars.HideSelection = false;
            listVars.MultiSelect = false;
            listVars.Columns.Add("变量", 110);
            listVars.Columns.Add("值", 100);
            listVars.Columns.Add("已确认含义", 420);
            varsPage.Controls.Add(listVars);
            varsPage.Controls.Add(varFilterPanel);
        }

        private void AddNumericField(
            TableLayoutPanel parent,
            int row,
            string labelText,
            string noteText,
            out NumericUpDown input)
        {
            Label label = new Label();
            label.Text = labelText;
            label.Dock = DockStyle.Fill;
            label.TextAlign = ContentAlignment.MiddleLeft;
            parent.Controls.Add(label, 0, row);

            input = new NumericUpDown();
            input.Minimum = 0;
            input.Maximum = 65535;
            input.Dock = DockStyle.Fill;
            input.Margin = new Padding(0, 4, 12, 4);
            input.TextAlign = HorizontalAlignment.Right;
            input.ValueChanged += Editor_ValueChanged;
            parent.Controls.Add(input, 1, row);

            Label note = new Label();
            note.Text = noteText;
            note.Dock = DockStyle.Fill;
            note.TextAlign = ContentAlignment.MiddleLeft;
            parent.Controls.Add(note, 2, row);
        }

        private void AddCharacterNumericField(
            TableLayoutPanel parent,
            int row,
            int labelColumn,
            string labelText,
            out Label label,
            out NumericUpDown input)
        {
            label = new Label();
            label.Text = labelText;
            label.Dock = DockStyle.Fill;
            label.TextAlign = ContentAlignment.MiddleLeft;
            label.Margin = new Padding(3, 0, 8, 0);
            parent.Controls.Add(label, labelColumn, row);

            input = new NumericUpDown();
            input.Minimum = 0;
            input.Maximum = 65535;
            input.Dock = DockStyle.Fill;
            input.Margin = new Padding(0, 5, 12, 5);
            input.TextAlign = HorizontalAlignment.Right;
            input.ValueChanged += Editor_ValueChanged;
            parent.Controls.Add(input, labelColumn + 1, row);
        }

        private void Browse_Click(object sender, EventArgs e)
        {
            using (FolderBrowserDialog dialog = new FolderBrowserDialog())
            {
                dialog.Description = "选择包含 RANCE3.exe 和 RANCE3SA.ALD 的游戏目录";
                dialog.ShowNewFolderButton = false;
                if (Directory.Exists(txtGameDir.Text))
                    dialog.SelectedPath = txtGameDir.Text;
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    txtGameDir.Text = dialog.SelectedPath;
                    LoadDirectory(dialog.SelectedPath);
                }
            }
        }

        private void Refresh_Click(object sender, EventArgs e)
        {
            LoadDirectory(txtGameDir.Text);
        }

        private void Slots_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (updatingControls)
                return;
            LoadSelectedSlot(true);
        }

        private void Character_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (updatingControls || loadedValues == null)
                return;
            CaptureDisplayedCharacterDraft();
            int selectedIndex = cboCharacter.SelectedIndex;
            if (selectedIndex < 0 || selectedIndex >= loadedValues.Characters.Count)
                return;

            R3CharacterId id = loadedValues.Characters[selectedIndex].Definition.Id;
            updatingControls = true;
            displayedCharacterId = id;
            ApplyCharacterDraftToControls(id);
            updatingControls = false;
            UpdatePendingState();
        }

        private void LoadSlot_Click(object sender, EventArgs e)
        {
            if (currentPath != null && File.Exists(currentPath))
            {
                string error;
                if (LoadSlotCore(currentPath, out error))
                    SetStatus("已重新加载 " + Path.GetFileName(currentPath));
                else
                    ShowError("加载失败", error);
            }
            else
            {
                LoadSelectedSlot(true);
            }
        }

        private void Editor_ValueChanged(object sender, EventArgs e)
        {
            if (updatingControls || loadedValues == null)
                return;
            CaptureDisplayedCharacterDraft();
            if (displayedCharacterId.HasValue)
                RefreshCharacterSummary(displayedCharacterId.Value);
            UpdatePendingState();
        }

        private void VarFilter_Changed(object sender, EventArgs e)
        {
            RefreshVariableList();
        }

        private void LevelUp_Click(object sender, EventArgs e)
        {
            if (!displayedCharacterId.HasValue || loadedValues == null)
                return;
            CaptureDisplayedCharacterDraft();
            R3CharacterDraft current = characterDrafts[displayedCharacterId.Value];
            try
            {
                int target = current.Level < 65535 ? current.Level + 1 : current.Level;
                ApplyLevelUpResult(displayedCharacterId.Value, target);
            }
            catch (Exception ex)
            {
                ShowError("无法应用成长助手", ex.Message);
            }
        }

        private void LevelTo_Click(object sender, EventArgs e)
        {
            if (!displayedCharacterId.HasValue || loadedValues == null)
                return;
            CaptureDisplayedCharacterDraft();
            try
            {
                ApplyLevelUpResult(
                    displayedCharacterId.Value,
                    (int)numTargetLevel.Value);
            }
            catch (Exception ex)
            {
                ShowError("无法应用成长助手", ex.Message);
            }
        }

        private void FillExperience_Click(object sender, EventArgs e)
        {
            if (!displayedCharacterId.HasValue || loadedValues == null)
                return;
            CaptureDisplayedCharacterDraft();
            try
            {
                ApplyFillExperienceResult(displayedCharacterId.Value);
            }
            catch (Exception ex)
            {
                ShowError("无法应用成长助手", ex.Message);
            }
        }

        private void ApplyLevelUpResult(R3CharacterId id, int targetLevel)
        {
            R3CharacterValues original = GetCharacterValues(id);
            R3GrowthResult result = R3Profile.ApplyLevelUp(
                original,
                characterDrafts[id],
                targetLevel);
            AssignGrowthResult(id, result);
        }

        private void ApplyFillExperienceResult(R3CharacterId id)
        {
            R3CharacterValues original = GetCharacterValues(id);
            R3GrowthResult result = R3Profile.FillNextLevelExperience(
                original,
                characterDrafts[id]);
            AssignGrowthResult(id, result);
        }

        private void AssignGrowthResult(R3CharacterId id, R3GrowthResult result)
        {
            characterDrafts[id] = result.Draft;
            updatingControls = true;
            displayedCharacterId = id;
            cboCharacter.SelectedIndex = (int)id;
            ApplyCharacterDraftToControls(id);
            updatingControls = false;
            lblGrowthMessage.Text = result.Message;
            SetStatus("成长助手已填入待保存草稿，尚未写盘。");
            UpdatePendingState();
        }

        private void Reset_Click(object sender, EventArgs e)
        {
            if (loadedValues == null)
                return;
            PopulateEditor(loadedValues);
            SetStatus("字段已还原为当前存档值，尚未写盘。");
        }

        private void Save_Click(object sender, EventArgs e)
        {
            if (loadedValues == null || currentPath == null)
                return;
            if (ProcessGuard.IsGameRunning())
            {
                ShowWarning("游戏正在运行", "检测到 RANCE3 正在运行。请先关闭游戏，再保存存档。");
                UpdateProcessState();
                return;
            }

            List<R3FieldChange> changes;
            try
            {
                changes = BuildEditorChanges();
            }
            catch (Exception ex)
            {
                ShowError("字段无效", ex.Message);
                return;
            }

            if (changes.Count == 0)
            {
                MessageBox.Show(
                    this,
                    "界面数值与当前存档一致，没有需要写入的改动。",
                    "没有改动",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            string warningText = BuildWarningText(changes);
            if (warningText.Length > 0)
            {
                DialogResult warningAnswer = MessageBox.Show(
                    this,
                    warningText + "\r\n\r\n仍要继续到改动预览吗？",
                    "数值边界警告",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning,
                    MessageBoxDefaultButton.Button2);
                if (warningAnswer != DialogResult.Yes)
                    return;
            }

            using (ChangePreviewDialog preview = new ChangePreviewDialog(currentPath, changes))
            {
                if (preview.ShowDialog(this) != DialogResult.OK)
                {
                    SetStatus("已取消写入，当前存档未改动。");
                    return;
                }
            }

            try
            {
                ProcessGuard.ThrowIfGameRunning();
                SaveContainer proposed = R3Profile.ApplyChanges(loadedBytes, changes);
                SaveWriter.Write(proposed, currentPath, loadedBytes);
                string error;
                if (!LoadSlotCore(currentPath, out error))
                    throw new IOException("写入完成，但重新加载失败：" + error);
                SetStatus("保存成功：" + Path.GetFileName(currentPath)
                    + "（" + changes.Count.ToString() + " 项改动，已创建 .bak）");
            }
            catch (Exception ex)
            {
                ShowError("保存失败", ex.Message);
                UpdatePendingState();
            }
        }

        private void Restore_Click(object sender, EventArgs e)
        {
            if (currentPath == null || loadedBytes == null)
                return;
            if (ProcessGuard.IsGameRunning())
            {
                ShowWarning("游戏正在运行", "检测到 RANCE3 正在运行。请先关闭游戏，再恢复存档。");
                UpdateProcessState();
                return;
            }
            if (!File.Exists(currentPath + ".bak"))
            {
                MessageBox.Show(
                    this,
                    "当前存档没有 .bak 备份。",
                    "没有备份",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            DialogResult answer = MessageBox.Show(
                this,
                "用 .bak 备份覆盖当前存档？\r\n\r\n恢复前会先把当前状态另存为 .before-restore.bak。",
                "恢复上一份存档",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2);
            if (answer != DialogResult.Yes)
                return;

            try
            {
                SaveWriter.RestoreBackup(currentPath, loadedBytes);
                string error;
                if (!LoadSlotCore(currentPath, out error))
                    throw new IOException("恢复完成，但重新加载失败：" + error);
                SetStatus("已从 .bak 恢复；恢复前状态保存在 .before-restore.bak。");
            }
            catch (Exception ex)
            {
                ShowError("恢复失败", ex.Message);
                UpdatePendingState();
            }
        }

        private void ProcessTimer_Tick(object sender, EventArgs e)
        {
            UpdateProcessState();
        }

        private void LoadDirectory(string directory)
        {
            if (!R3Profile.IsGameDirectory(directory))
            {
                slots = new List<R3SlotInfo>();
                updatingControls = true;
                cboSlots.Items.Clear();
                updatingControls = false;
                ClearLoadedSlot();
                SetStatus("请选择包含 RANCE3.exe 和 RANCE3SA.ALD 的游戏目录。");
                UpdateProcessState();
                return;
            }

            slots = R3Profile.FindSlots(directory);
            updatingControls = true;
            cboSlots.Items.Clear();
            for (int index = 0; index < slots.Count; index++)
                cboSlots.Items.Add(slots[index]);
            if (slots.Count > 0)
                cboSlots.SelectedIndex = 0;
            updatingControls = false;

            if (slots.Count == 0)
            {
                ClearLoadedSlot();
                SetStatus("游戏目录有效，但没有找到 RANCE3SA.asd–RANCE3SZ.asd。");
            }
            else
            {
                LoadSelectedSlot(false);
            }
            UpdateProcessState();
        }

        private void LoadSelectedSlot(bool showErrors)
        {
            R3SlotInfo slot = cboSlots.SelectedItem as R3SlotInfo;
            if (slot == null)
                return;

            string error;
            if (!LoadSlotCore(slot.FilePath, out error))
            {
                ClearLoadedSlot();
                if (showErrors)
                    ShowError("加载失败", error);
                else
                    SetStatus(error);
                return;
            }
            SetStatus("已加载 " + slot.FileName + "，尚未写盘。");
        }

        private bool LoadSlotCore(string path, out string error)
        {
            error = String.Empty;
            try
            {
                if (ProcessGuard.IsGameRunning())
                    throw new IOException("检测到 RANCE3 正在运行，请先关闭游戏再加载存档。");

                byte[] bytes = File.ReadAllBytes(path);
                SaveContainer save = SaveContainer.FromBytes(bytes);
                R3LoadedValues values = R3Profile.Read(save);

                currentPath = Path.GetFullPath(path);
                loadedBytes = bytes;
                loadedValues = values;
                PopulateEditor(values);
                PopulateVariableList(save);
                lblSlotInfo.Text = String.Format(
                    "{0} · 页 0：{1} 槽 · 非零 {2} 项",
                    save.Format,
                    GetValueCount(save, 0),
                    save.GetNonZeroValues(0).Count);
                UpdateProcessState();
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        private void PopulateEditor(R3LoadedValues values)
        {
            updatingControls = true;
            numMoney.Value = values.Money;
            numHealingHerb.Value = values.HealingHerb;
            characterDrafts.Clear();
            cboCharacter.Items.Clear();
            for (int index = 0; index < values.Characters.Count; index++)
            {
                R3CharacterValues character = values.Characters[index];
                characterDrafts.Add(character.Definition.Id, character.ToDraft());
                cboCharacter.Items.Add(character.Definition);
            }
            if (cboCharacter.Items.Count > 0)
            {
                cboCharacter.SelectedIndex = 0;
                displayedCharacterId = values.Characters[0].Definition.Id;
                ApplyCharacterDraftToControls(displayedCharacterId.Value);
            }
            else
            {
                displayedCharacterId = null;
            }
            updatingControls = false;
            UpdatePendingState();
        }

        private void CaptureDisplayedCharacterDraft()
        {
            if (loadedValues == null || !displayedCharacterId.HasValue)
                return;
            R3CharacterDraft draft = characterDrafts[displayedCharacterId.Value];
            draft.Level = (int)numCharLevel.Value;
            draft.Exp = (int)numCharExp.Value;
            draft.Hp = (int)numCharHp.Value;
            draft.Sp = (int)numCharSp.Value;
        }

        private void ApplyCharacterDraftToControls(R3CharacterId id)
        {
            R3CharacterValues values = GetCharacterValues(id);
            R3CharacterDraft draft = characterDrafts[id];
            R3CharacterDef definition = values.Definition;
            lblCharLevel.Text = String.Format("等级（VAR{0}）", definition.LevelVariable);
            lblCharExp.Text = String.Format("经验（VAR{0}）", definition.ExpVariable);
            lblCharHp.Text = String.Format("当前 HP（VAR{0}）", definition.HpVariable);
            lblCharSp.Text = String.Format("当前 SP（VAR{0}）", definition.SpVariable);
            numCharLevel.Value = draft.Level;
            numCharExp.Value = draft.Exp;
            numCharHp.Value = draft.Hp;
            numCharSp.Value = draft.Sp;
            numTargetLevel.Value = draft.Level < 65535 ? draft.Level + 1 : draft.Level;
            RefreshCharacterSummary(id);
            lblGrowthMessage.Text = values.IsPresent
                ? "可使用成长助手；操作结果会进入待保存草稿。"
                : "该角色当前未入队，成长助手已禁用；仍可手动编辑字段。";
        }

        private void RefreshCharacterSummary(R3CharacterId id)
        {
            R3CharacterValues values = GetCharacterValues(id);
            R3CharacterDraft draft = characterDrafts[id];
            R3CharacterDef definition = values.Definition;
            long derivedHpMax = definition.CalculateHpMax(draft.Level);
            long derivedSpMax = definition.CalculateSpMax(draft.Level);

            string presenceText;
            if (definition.PresenceVariable >= 0)
            {
                presenceText = String.Format(
                    "{0} · VAR{1}{2}0",
                    values.IsPresent ? "已入队" : "未入队",
                    definition.PresenceVariable,
                    values.IsPresent ? "≠" : "=");
            }
            else
            {
                presenceText = String.Format(
                    "跟随兰斯 · VAR{0}{1}0",
                    definition.FollowPresenceVariable,
                    values.IsPresent ? "≠" : "=");
            }

            if (definition.HasStoredMaxima)
            {
                int storedHp = draft.StoredHpMax.HasValue
                    ? draft.StoredHpMax.Value
                    : values.StoredHpMax.Value;
                int storedSp = draft.StoredSpMax.HasValue
                    ? draft.StoredSpMax.Value
                    : values.StoredSpMax.Value;
                lblCharacterMax.Text = String.Format(
                    "{0}；按草稿等级 {1} 计算：HP 上限 {2} / SP 上限 {3}；已存储显示上限：HP {4} / SP {5}。",
                    presenceText,
                    draft.Level,
                    derivedHpMax,
                    derivedSpMax,
                    storedHp,
                    storedSp);
            }
            else
            {
                lblCharacterMax.Text = String.Format(
                    "{0}；按草稿等级 {1} 计算：HP 上限 {2} / SP 上限 {3}；该角色没有独立存储的上限字段。",
                    presenceText,
                    draft.Level,
                    derivedHpMax,
                    derivedSpMax);
            }

            string limitText = definition.TalentLevelLimit > 0
                ? String.Format("才能限界 {0} 级", definition.TalentLevelLimit)
                : "未发现硬编码才能限界";
            lblCharacterRule.Text = String.Format(
                "HP 上限 = 等级 × {0} + {1}；SP 上限 = 等级 × {2} + {3}；{4}。\r\n直接编辑等级不会联动经验或 HP/SP；成长助手会按原版规则联动。",
                definition.HpPerLevel,
                definition.HpBase,
                definition.SpPerLevel,
                definition.SpBase,
                limitText);
        }

        private R3CharacterValues GetCharacterValues(R3CharacterId id)
        {
            return loadedValues.Characters[(int)id];
        }

        private void PopulateVariableList(SaveContainer save)
        {
            currentVariables = save.GetNonZeroValues(0);
            RefreshVariableList();
        }

        private void RefreshVariableList()
        {
            string filter = txtVarFilter.Text.Trim();
            listVars.BeginUpdate();
            try
            {
                listVars.Items.Clear();
                for (int index = 0; index < currentVariables.Count; index++)
                {
                    KeyValuePair<int, ushort> value = currentVariables[index];
                    string variableName = "VAR" + value.Key.ToString();
                    string label = R3Profile.GetKnownLabel(value.Key);
                    string meaning = label.Length == 0 ? "未开放/只读" : label;
                    if (filter.Length > 0 &&
                        variableName.IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0 &&
                        value.Value.ToString().IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0 &&
                        meaning.IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        continue;
                    }
                    ListViewItem item = new ListViewItem(variableName);
                    item.SubItems.Add(value.Value.ToString());
                    item.SubItems.Add(meaning);
                    listVars.Items.Add(item);
                }
            }
            finally
            {
                listVars.EndUpdate();
            }
        }

        private List<R3FieldChange> BuildEditorChanges()
        {
            if (loadedValues == null)
                return new List<R3FieldChange>();
            CaptureDisplayedCharacterDraft();
            List<R3CharacterDraft> drafts = new List<R3CharacterDraft>();
            for (int index = 0; index < loadedValues.Characters.Count; index++)
            {
                R3CharacterId id = loadedValues.Characters[index].Definition.Id;
                drafts.Add(characterDrafts[id]);
            }
            return R3Profile.BuildAllChanges(
                loadedValues,
                (int)numMoney.Value,
                (int)numHealingHerb.Value,
                drafts);
        }

        private void UpdatePendingState()
        {
            bool running = ProcessGuard.IsGameRunning();
            bool valid = true;
            int count = 0;
            if (loadedValues != null)
            {
                try
                {
                    count = BuildEditorChanges().Count;
                }
                catch
                {
                    valid = false;
                }
            }

            if (loadedValues == null)
                lblPending.Text = "尚未加载存档";
            else if (!valid)
                lblPending.Text = "当前输入不符合字段规则，不能保存";
            else if (count == 0)
                lblPending.Text = "没有待保存改动";
            else
                lblPending.Text = "待保存改动：" + count.ToString() + " 项";
            lblPending.ForeColor = valid ? SystemColors.ControlText : Color.Firebrick;

            btnSave.Enabled = loadedValues != null && valid && count > 0 && !running;
            btnReset.Enabled = loadedValues != null && count > 0 && !running;
            btnRestore.Enabled = currentPath != null
                && File.Exists(currentPath + ".bak")
                && !running;
            btnLoadSlot.Enabled = !running;
            cboSlots.Enabled = !running;
            btnRefresh.Enabled = !running;

            bool canUseGrowth = loadedValues != null
                && displayedCharacterId.HasValue
                && GetCharacterValues(displayedCharacterId.Value).IsPresent
                && !running;
            btnLevelUp.Enabled = canUseGrowth;
            btnLevelTo.Enabled = canUseGrowth;
            btnFillExp.Enabled = canUseGrowth;
            numTargetLevel.Enabled = canUseGrowth;
        }

        private void UpdateProcessState()
        {
            bool running = ProcessGuard.IsGameRunning();
            lblProcess.Text = running
                ? "● RANCE3 正在运行：保存、恢复和重新加载已锁定。"
                : "● RANCE3 未运行：可以读取和安全写盘。";
            lblProcess.ForeColor = running ? Color.Firebrick : Color.DarkGreen;
            UpdatePendingState();
        }

        private string BuildWarningText(IList<R3FieldChange> changes)
        {
            StringBuilder builder = new StringBuilder();
            for (int index = 0; index < changes.Count; index++)
            {
                R3FieldChange change = changes[index];
                if (String.IsNullOrEmpty(change.Warning))
                    continue;
                if (builder.Length > 0)
                    builder.Append("\r\n");
                builder.Append(change.Name);
                builder.Append("：");
                builder.Append(change.Warning);
            }
            return builder.ToString();
        }

        private void ClearLoadedSlot()
        {
            currentPath = null;
            loadedBytes = null;
            loadedValues = null;
            displayedCharacterId = null;
            characterDrafts.Clear();
            updatingControls = true;
            numMoney.Value = 0;
            numHealingHerb.Value = 0;
            cboCharacter.Items.Clear();
            numCharLevel.Value = 0;
            numCharExp.Value = 0;
            numCharHp.Value = 0;
            numCharSp.Value = 0;
            numTargetLevel.Value = 0;
            lblCharacterMax.Text = "加载存档后显示角色与派生上限。";
            lblCharacterRule.Text = "HP/SP 上限按角色等级公式计算；当前字段范围均为 0–65535。";
            lblGrowthMessage.Text = "选择已入队角色后可使用成长助手。";
            lblSlotInfo.Text = "未加载";
            currentVariables = new List<KeyValuePair<int, ushort>>();
            txtVarFilter.Text = String.Empty;
            listVars.Items.Clear();
            updatingControls = false;
            UpdatePendingState();
        }

        private void SetStatus(string text)
        {
            statusLabel.Text = text;
        }

        private void ShowError(string title, string message)
        {
            MessageBox.Show(this, message, title, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        private void ShowWarning(string title, string message)
        {
            MessageBox.Show(this, message, title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private static int GetValueCount(SaveContainer save, int pageNumber)
        {
            SavePageInfo page;
            return save.TryGetPage(pageNumber, out page) ? page.ValueCount : 0;
        }

        internal void SetGameDirectoryForTest(string directory)
        {
            txtGameDir.Text = directory;
            LoadDirectory(directory);
        }

        internal bool SelectSlotForTest(string fileName)
        {
            for (int index = 0; index < cboSlots.Items.Count; index++)
            {
                R3SlotInfo slot = cboSlots.Items[index] as R3SlotInfo;
                if (slot != null && String.Equals(
                    slot.FileName,
                    fileName,
                    StringComparison.OrdinalIgnoreCase))
                {
                    cboSlots.SelectedIndex = index;
                    return loadedValues != null
                        && String.Equals(
                            Path.GetFileName(currentPath),
                            fileName,
                            StringComparison.OrdinalIgnoreCase);
                }
            }
            return false;
        }

        internal void SetEditorValuesForTest(int money, int healingHerb, int ranceHp)
        {
            if (loadedValues == null)
                return;
            CaptureDisplayedCharacterDraft();
            updatingControls = true;
            numMoney.Value = money;
            numHealingHerb.Value = healingHerb;
            characterDrafts[R3CharacterId.Rance].Hp = ranceHp;
            if (displayedCharacterId.HasValue &&
                displayedCharacterId.Value == R3CharacterId.Rance)
            {
                numCharHp.Value = ranceHp;
                RefreshCharacterSummary(R3CharacterId.Rance);
            }
            updatingControls = false;
            UpdatePendingState();
        }

        internal void SetCharacterEditorValuesForTest(
            R3CharacterId id,
            int level,
            int exp,
            int hp,
            int sp)
        {
            if (loadedValues == null)
                return;
            CaptureDisplayedCharacterDraft();
            R3CharacterDraft draft = characterDrafts[id];
            draft.Level = level;
            draft.Exp = exp;
            draft.Hp = hp;
            draft.Sp = sp;
            updatingControls = true;
            displayedCharacterId = id;
            cboCharacter.SelectedIndex = (int)id;
            ApplyCharacterDraftToControls(id);
            updatingControls = false;
            UpdatePendingState();
        }

        internal string ApplyLevelUpForTest(R3CharacterId id, int targetLevel)
        {
            CaptureDisplayedCharacterDraft();
            R3CharacterValues original = GetCharacterValues(id);
            R3GrowthResult result = R3Profile.ApplyLevelUp(
                original,
                characterDrafts[id],
                targetLevel);
            AssignGrowthResult(id, result);
            return result.Message;
        }

        internal string FillNextExperienceForTest(R3CharacterId id)
        {
            CaptureDisplayedCharacterDraft();
            R3CharacterValues original = GetCharacterValues(id);
            R3GrowthResult result = R3Profile.FillNextLevelExperience(
                original,
                characterDrafts[id]);
            AssignGrowthResult(id, result);
            return result.Message;
        }

        internal void ResetFieldsForTest()
        {
            if (loadedValues != null)
                PopulateEditor(loadedValues);
        }

        internal int PendingChangeCountForTest()
        {
            try
            {
                return BuildEditorChanges().Count;
            }
            catch
            {
                return -1;
            }
        }

        internal string StatusForTest
        {
            get { return statusLabel.Text; }
        }

        internal bool CanSaveForTest
        {
            get { return btnSave.Enabled; }
        }

        internal bool CanRestoreForTest
        {
            get { return btnRestore.Enabled; }
        }

        internal bool CanUseGrowthForTest
        {
            get { return btnLevelUp.Enabled; }
        }
    }
}
