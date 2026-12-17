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
        private const string AppVersion = "1.0.0";
        internal const MessageBoxDefaultButton DestructiveDefaultButton =
            MessageBoxDefaultButton.Button2;
        private readonly Timer processTimer;
        private readonly Dictionary<R3CharacterId, R3CharacterDraft> characterDrafts =
            new Dictionary<R3CharacterId, R3CharacterDraft>();

        private TextBox txtGameDir;
        private Button btnBrowse;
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
        private ListView listDiagnostics;
        private Label lblDiagnosticSummary;
        private Button btnFixDiagnostics;
        private Label lblProgressStage;
        private Label lblProgressMap;
        private Label lblProgressScene;
        private ListView lvBackups;
        private TextBox txtBackupNote;
        private Button btnSaveNote;
        private Button btnSnapshotNow;
        private Button btnRestoreSnapshot;
        private Button btnRefreshBackups;
        private Label lblPending;
        private Button btnReset;
        private Button btnRestore;
        private Button btnSave;
        private Label statusLabel;

        private bool updatingControls;
        private bool updatingBackupSelection;
        private R3CharacterId? displayedCharacterId;
        private List<R3SlotInfo> slots = new List<R3SlotInfo>();
        private string currentPath;
        private byte[] loadedBytes;
        private R3LoadedValues loadedValues;
        private R3DiagnosticResult diagnosticResult;
        private List<KeyValuePair<int, ushort>> currentVariables =
            new List<KeyValuePair<int, ushort>>();

        public TrainerForm()
        {
            SuspendLayout();
            DpiLayout.PrepareForm(this);
            Text = "兰斯3 存档修改器 " + AppVersion;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(860, 650);
            MinimumSize = new Size(780, 560);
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
            shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 106F));
            shell.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 54F));
            Controls.Add(shell);

            TableLayoutPanel top = new TableLayoutPanel();
            top.Dock = DockStyle.Fill;
            top.Margin = new Padding(0);
            top.Padding = new Padding(10, 8, 20, 1);
            top.ColumnCount = 3;
            top.RowCount = 3;
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 70F));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 105F));
            top.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
            top.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            top.RowStyles.Add(new RowStyle(SizeType.Absolute, 29F));
            shell.Controls.Add(top, 0, 0);

            Label dirLabel = new Label();
            dirLabel.Text = "游戏目录";
            dirLabel.AutoSize = false;
            dirLabel.Dock = DockStyle.Fill;
            dirLabel.TextAlign = ContentAlignment.MiddleLeft;
            dirLabel.Margin = new Padding(0, 3, 0, 3);
            top.Controls.Add(dirLabel, 0, 0);

            txtGameDir = new TextBox();
            txtGameDir.Dock = DockStyle.Fill;
            txtGameDir.Margin = new Padding(0, 4, 10, 4);
            top.Controls.Add(txtGameDir, 1, 0);

            btnBrowse = new Button();
            btnBrowse.Text = "浏览...";
            btnBrowse.Dock = DockStyle.Fill;
            btnBrowse.Margin = new Padding(0, 2, 0, 3);
            btnBrowse.Click += Browse_Click;
            top.Controls.Add(btnBrowse, 2, 0);

            Label slotLabel = new Label();
            slotLabel.Text = "存档槽";
            slotLabel.AutoSize = false;
            slotLabel.Dock = DockStyle.Fill;
            slotLabel.TextAlign = ContentAlignment.MiddleLeft;
            slotLabel.Margin = new Padding(0, 3, 0, 3);
            top.Controls.Add(slotLabel, 0, 1);

            cboSlots = new ComboBox();
            cboSlots.DropDownStyle = ComboBoxStyle.DropDownList;
            cboSlots.Dock = DockStyle.Fill;
            cboSlots.Margin = new Padding(0, 6, 10, 6);
            cboSlots.SelectedIndexChanged += Slots_SelectedIndexChanged;
            top.Controls.Add(cboSlots, 1, 1);

            btnLoadSlot = new Button();
            btnLoadSlot.Text = "重新读取";
            btnLoadSlot.Dock = DockStyle.Fill;
            btnLoadSlot.Margin = new Padding(0, 3, 0, 6);
            btnLoadSlot.Click += LoadSlot_Click;
            top.Controls.Add(btnLoadSlot, 2, 1);

            TableLayoutPanel statusRow = new TableLayoutPanel();
            statusRow.Dock = DockStyle.Fill;
            statusRow.Margin = new Padding(0);
            statusRow.ColumnCount = 2;
            statusRow.RowCount = 1;
            statusRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55F));
            statusRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45F));
            statusRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            top.Controls.Add(statusRow, 0, 2);
            top.SetColumnSpan(statusRow, 3);

            lblSlotInfo = new Label();
            lblSlotInfo.Text = "尚未读取存档";
            lblSlotInfo.AutoSize = false;
            lblSlotInfo.Dock = DockStyle.Fill;
            lblSlotInfo.TextAlign = ContentAlignment.MiddleLeft;
            lblSlotInfo.Margin = new Padding(0, 4, 10, 2);
            statusRow.Controls.Add(lblSlotInfo, 0, 0);

            lblProcess = new Label();
            lblProcess.Text = "";
            lblProcess.AutoSize = false;
            lblProcess.Dock = DockStyle.Fill;
            lblProcess.TextAlign = ContentAlignment.MiddleLeft;
            lblProcess.Margin = new Padding(20, 4, 0, 2);
            statusRow.Controls.Add(lblProcess, 1, 0);

            TabControl tabs = new TabControl();
            tabs.Dock = DockStyle.Fill;
            shell.Controls.Add(tabs, 0, 1);

            BuildBasicPage(tabs);
            BuildCharacterPage(tabs);
            BuildVariablesPage(tabs);
            BuildDiagnosticsPage(tabs);
            BuildHistoryPage(tabs);

            TableLayoutPanel bottom = new TableLayoutPanel();
            bottom.Dock = DockStyle.Fill;
            bottom.Margin = new Padding(0);
            bottom.Padding = new Padding(10, 8, 10, 8);
            bottom.ColumnCount = 2;
            bottom.RowCount = 2;
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 350F));
            bottom.RowStyles.Add(new RowStyle(SizeType.Absolute, 19F));
            bottom.RowStyles.Add(new RowStyle(SizeType.Absolute, 19F));
            shell.Controls.Add(bottom, 0, 2);

            lblPending = new Label();
            lblPending.AutoSize = false;
            lblPending.Dock = DockStyle.Fill;
            lblPending.TextAlign = ContentAlignment.MiddleLeft;
            lblPending.Margin = new Padding(0, 0, 10, 0);
            bottom.Controls.Add(lblPending, 0, 0);

            statusLabel = new Label();
            statusLabel.AutoSize = false;
            statusLabel.Dock = DockStyle.Fill;
            statusLabel.TextAlign = ContentAlignment.MiddleLeft;
            statusLabel.Margin = new Padding(0, 0, 10, 0);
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
            btnSave.Text = "应用并保存";
            btnSave.Width = 108;
            btnSave.Height = 30;
            btnSave.Click += Save_Click;
            actions.Controls.Add(btnSave);

            btnRestore = new Button();
            btnRestore.Text = "撤销上次备份";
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
            TabPage basicPage = new TabPage("常用");
            basicPage.Padding = new Padding(10);
            tabs.TabPages.Add(basicPage);

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.Margin = new Padding(0);
            layout.Padding = new Padding(0);
            layout.ColumnCount = 2;
            layout.RowCount = 3;
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 176F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 52F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            basicPage.Controls.Add(layout);

            GroupBox moneyGroup = new GroupBox();
            moneyGroup.Text = "金钱";
            moneyGroup.Dock = DockStyle.Fill;
            moneyGroup.Margin = new Padding(0, 0, 8, 8);
            moneyGroup.Padding = new Padding(12, 8, 12, 10);
            layout.Controls.Add(moneyGroup, 0, 0);
            AddBasicGroupField(
                moneyGroup,
                "金钱 VAR93",
                "建议 0–60000；保留原始 16 位值，不静默截断。",
                out numMoney);

            GroupBox itemGroup = new GroupBox();
            itemGroup.Text = "消耗品";
            itemGroup.Dock = DockStyle.Fill;
            itemGroup.Margin = new Padding(8, 0, 0, 8);
            itemGroup.Padding = new Padding(12, 8, 12, 10);
            layout.Controls.Add(itemGroup, 1, 0);
            AddBasicGroupField(
                itemGroup,
                "世色癌 VAR190",
                "商店在数量 >30 时停止出售；范围 0–65535。",
                out numHealingHerb);

            Label bounds = new Label();
            bounds.Dock = DockStyle.Fill;
            bounds.TextAlign = ContentAlignment.MiddleLeft;
            bounds.Margin = new Padding(0, 0, 0, 0);
            bounds.Text = "所有改动先经过统一差异预览，确认后生成 .bak 并原子写入；原始字段范围均为 0–65535。";
            layout.Controls.Add(bounds, 0, 1);
            layout.SetColumnSpan(bounds, 2);
        }

        private void AddBasicGroupField(
            GroupBox group,
            string labelText,
            string noteText,
            out NumericUpDown input)
        {
            TableLayoutPanel fields = new TableLayoutPanel();
            fields.Dock = DockStyle.Fill;
            fields.Margin = new Padding(0);
            fields.ColumnCount = 2;
            fields.RowCount = 2;
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150F));
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            fields.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            Label label = new Label();
            label.Text = labelText;
            label.Dock = DockStyle.Fill;
            label.TextAlign = ContentAlignment.MiddleLeft;
            label.Margin = new Padding(0, 0, 8, 0);
            fields.Controls.Add(label, 0, 0);

            input = new NumericUpDown();
            input.Minimum = 0;
            input.Maximum = 65535;
            input.Dock = DockStyle.Fill;
            input.Margin = new Padding(0, 4, 10, 4);
            input.TextAlign = HorizontalAlignment.Right;
            input.ValueChanged += Editor_ValueChanged;
            fields.Controls.Add(input, 1, 0);

            Label note = new Label();
            note.Text = noteText;
            note.Dock = DockStyle.Fill;
            note.TextAlign = ContentAlignment.TopLeft;
            note.Margin = new Padding(0, 4, 6, 0);
            fields.Controls.Add(note, 0, 1);
            fields.SetColumnSpan(note, 2);
            group.Controls.Add(fields);
        }

        private void BuildCharacterPage(TabControl tabs)
        {
            TabPage characterPage = new TabPage("角色");
            characterPage.Padding = new Padding(10);
            tabs.TabPages.Add(characterPage);

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.Margin = new Padding(0);
            layout.Padding = new Padding(0);
            layout.ColumnCount = 1;
            layout.RowCount = 2;
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 158F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            characterPage.Controls.Add(layout);

            GroupBox helperGroup = new GroupBox();
            helperGroup.Text = "按原版规则升级（只填入待保存草稿）";
            helperGroup.Dock = DockStyle.Fill;
            helperGroup.Margin = new Padding(0, 0, 0, 8);
            helperGroup.Padding = new Padding(10, 6, 10, 8);
            layout.Controls.Add(helperGroup, 0, 0);

            TableLayoutPanel helperLayout = new TableLayoutPanel();
            helperLayout.Dock = DockStyle.Fill;
            helperLayout.Margin = new Padding(0);
            helperLayout.Padding = new Padding(0);
            helperLayout.ColumnCount = 1;
            helperLayout.RowCount = 3;
            helperLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            helperLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
            helperLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
            helperLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            helperGroup.Controls.Add(helperLayout);

            TableLayoutPanel selectorRow = new TableLayoutPanel();
            selectorRow.Dock = DockStyle.Fill;
            selectorRow.Margin = new Padding(0);
            selectorRow.ColumnCount = 2;
            selectorRow.RowCount = 1;
            selectorRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            selectorRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            selectorRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            helperLayout.Controls.Add(selectorRow, 0, 0);

            Label characterLabel = new Label();
            characterLabel.Text = "角色";
            characterLabel.AutoSize = true;
            characterLabel.Anchor = AnchorStyles.Left;
            characterLabel.Margin = new Padding(0, 0, 10, 0);
            selectorRow.Controls.Add(characterLabel, 0, 0);

            cboCharacter = new ComboBox();
            cboCharacter.DropDownStyle = ComboBoxStyle.DropDownList;
            cboCharacter.Dock = DockStyle.Fill;
            cboCharacter.Margin = new Padding(0, 4, 10, 4);
            cboCharacter.SelectedIndexChanged += Character_SelectedIndexChanged;
            selectorRow.Controls.Add(cboCharacter, 1, 0);

            TableLayoutPanel helperRow = new TableLayoutPanel();
            helperRow.Dock = DockStyle.Fill;
            helperRow.Margin = new Padding(0);
            helperRow.ColumnCount = 6;
            helperRow.RowCount = 1;
            helperRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            helperRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 80F));
            helperRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            helperRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 122F));
            helperRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 122F));
            helperRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 142F));
            helperRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            helperLayout.Controls.Add(helperRow, 0, 1);

            Label targetLabel = new Label();
            targetLabel.Text = "目标等级";
            targetLabel.AutoSize = true;
            targetLabel.Anchor = AnchorStyles.Left;
            targetLabel.Margin = new Padding(0, 0, 8, 0);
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
            btnLevelUp.Text = "升一级（扣经验）";
            btnLevelUp.Width = 116;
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
            lblGrowthMessage.Margin = new Padding(0, 0, 0, 0);
            helperLayout.Controls.Add(lblGrowthMessage, 0, 2);

            GroupBox attributesGroup = new GroupBox();
            attributesGroup.Text = "角色属性（16 位变量，写入前请确认游戏已关闭）";
            attributesGroup.Dock = DockStyle.Fill;
            attributesGroup.Margin = new Padding(0, 0, 0, 0);
            attributesGroup.Padding = new Padding(12, 8, 12, 8);
            layout.Controls.Add(attributesGroup, 0, 1);

            TableLayoutPanel attributesLayout = new TableLayoutPanel();
            attributesLayout.Dock = DockStyle.Fill;
            attributesLayout.Margin = new Padding(0);
            attributesLayout.Padding = new Padding(0);
            attributesLayout.ColumnCount = 1;
            attributesLayout.RowCount = 4;
            attributesLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            attributesLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28F));
            attributesLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 84F));
            attributesLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 56F));
            attributesLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            attributesGroup.Controls.Add(attributesLayout);

            lblCharacterMax = new Label();
            lblCharacterMax.Dock = DockStyle.Fill;
            lblCharacterMax.TextAlign = ContentAlignment.MiddleLeft;
            lblCharacterMax.Margin = new Padding(0);
            attributesLayout.Controls.Add(lblCharacterMax, 0, 0);

            TableLayoutPanel editor = new TableLayoutPanel();
            editor.Dock = DockStyle.Fill;
            editor.Margin = new Padding(0);
            editor.ColumnCount = 4;
            editor.RowCount = 2;
            editor.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160F));
            editor.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 230F));
            editor.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160F));
            editor.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 230F));
            editor.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
            editor.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
            attributesLayout.Controls.Add(editor, 0, 1);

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
            lblCharacterRule.Margin = new Padding(0);
            attributesLayout.Controls.Add(lblCharacterRule, 0, 2);

            Label roleNote = new Label();
            roleNote.Dock = DockStyle.Fill;
            roleNote.TextAlign = ContentAlignment.TopLeft;
            roleNote.Text = "未入队角色仍可手动编辑已存储字段，但成长助手禁用。";
            roleNote.Margin = new Padding(0, 4, 0, 0);
            attributesLayout.Controls.Add(roleNote, 0, 3);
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

        private void BuildDiagnosticsPage(TabControl tabs)
        {
            TabPage diagnosticsPage = new TabPage("体检与进度");
            diagnosticsPage.Padding = new Padding(10);
            tabs.TabPages.Add(diagnosticsPage);

            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.Margin = new Padding(0);
            root.Padding = new Padding(0);
            root.ColumnCount = 1;
            root.RowCount = 3;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 140F));
            diagnosticsPage.Controls.Add(root);

            TableLayoutPanel summaryRow = new TableLayoutPanel();
            summaryRow.Dock = DockStyle.Fill;
            summaryRow.Margin = new Padding(0);
            summaryRow.ColumnCount = 2;
            summaryRow.RowCount = 1;
            summaryRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            summaryRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 168F));
            summaryRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            root.Controls.Add(summaryRow, 0, 0);

            lblDiagnosticSummary = new Label();
            lblDiagnosticSummary.Dock = DockStyle.Fill;
            lblDiagnosticSummary.TextAlign = ContentAlignment.MiddleLeft;
            lblDiagnosticSummary.Margin = new Padding(0, 0, 10, 0);
            lblDiagnosticSummary.Text = "加载存档后显示体检结果。";
            summaryRow.Controls.Add(lblDiagnosticSummary, 0, 0);

            btnFixDiagnostics = new Button();
            btnFixDiagnostics.Text = "一键修复可修复项";
            btnFixDiagnostics.Dock = DockStyle.Fill;
            btnFixDiagnostics.Margin = new Padding(4, 4, 0, 4);
            btnFixDiagnostics.Click += FixDiagnostics_Click;
            summaryRow.Controls.Add(btnFixDiagnostics, 1, 0);

            listDiagnostics = new ListView();
            listDiagnostics.Dock = DockStyle.Fill;
            listDiagnostics.View = View.Details;
            listDiagnostics.FullRowSelect = true;
            listDiagnostics.MultiSelect = false;
            listDiagnostics.HideSelection = false;
            listDiagnostics.GridLines = true;
            listDiagnostics.Columns.Add("角色", 100);
            listDiagnostics.Columns.Add("处理", 100);
            listDiagnostics.Columns.Add("问题与建议", 580);
            listDiagnostics.Resize += delegate { ResizeDiagnosticColumns(); };
            root.Controls.Add(listDiagnostics, 0, 1);

            GroupBox progressGroup = new GroupBox();
            progressGroup.Text = "基础进度（只读）";
            progressGroup.Dock = DockStyle.Fill;
            progressGroup.Margin = new Padding(0, 8, 0, 0);
            progressGroup.Padding = new Padding(10, 6, 10, 8);
            root.Controls.Add(progressGroup, 0, 2);

            TableLayoutPanel progressLayout = new TableLayoutPanel();
            progressLayout.Dock = DockStyle.Fill;
            progressLayout.Margin = new Padding(0);
            progressLayout.Padding = new Padding(0);
            progressLayout.ColumnCount = 1;
            progressLayout.RowCount = 4;
            progressLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            progressLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
            progressLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 23F));
            progressLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 23F));
            progressLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 23F));
            progressGroup.Controls.Add(progressLayout);

            Label progressNote = new Label();
            progressNote.Dock = DockStyle.Fill;
            progressNote.TextAlign = ContentAlignment.TopLeft;
            progressNote.Margin = new Padding(0);
            progressNote.Text = "VAR210 会与地图、队伍和剧情初始化成组变化；尚无可证明安全的独立写入项，因此保持只读。";
            progressLayout.Controls.Add(progressNote, 0, 0);

            lblProgressStage = new Label();
            lblProgressStage.Dock = DockStyle.Fill;
            lblProgressStage.TextAlign = ContentAlignment.MiddleLeft;
            lblProgressStage.Margin = new Padding(0);
            lblProgressStage.Text = "剧情阶段 VAR210：尚未读取";
            progressLayout.Controls.Add(lblProgressStage, 0, 1);

            lblProgressMap = new Label();
            lblProgressMap.Dock = DockStyle.Fill;
            lblProgressMap.TextAlign = ContentAlignment.MiddleLeft;
            lblProgressMap.Margin = new Padding(0);
            lblProgressMap.Text = "地图编号 VAR194：尚未读取";
            progressLayout.Controls.Add(lblProgressMap, 0, 2);

            lblProgressScene = new Label();
            lblProgressScene.Dock = DockStyle.Fill;
            lblProgressScene.TextAlign = ContentAlignment.MiddleLeft;
            lblProgressScene.Margin = new Padding(0);
            lblProgressScene.Text = "当前场景索引：尚未读取";
            progressLayout.Controls.Add(lblProgressScene, 0, 3);
        }

        private void BuildHistoryPage(TabControl tabs)
        {
            TabPage historyPage = new TabPage("备份与恢复");
            tabs.TabPages.Add(historyPage);

            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.Padding = new Padding(12);
            root.ColumnCount = 1;
            root.RowCount = 4;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 52F));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
            historyPage.Controls.Add(root);

            Label description = new Label();
            description.Dock = DockStyle.Fill;
            description.Margin = new Padding(0);
            description.Text = "每次保存前会自动创建快照；首次快照标记为“原始”并永久保留，自动与手动快照各保留最近 20 份。\r\n恢复快照前会先备份当前存档，游戏运行时禁止恢复。";
            root.Controls.Add(description, 0, 0);

            lvBackups = new ListView();
            lvBackups.Dock = DockStyle.Fill;
            lvBackups.View = View.Details;
            lvBackups.FullRowSelect = true;
            lvBackups.MultiSelect = false;
            lvBackups.HideSelection = false;
            lvBackups.GridLines = true;
            lvBackups.Columns.Add("时间", 150);
            lvBackups.Columns.Add("类型", 58);
            lvBackups.Columns.Add("大小", 72);
            lvBackups.Columns.Add("备注", 360);
            lvBackups.SelectedIndexChanged += BackupSelection_Changed;
            lvBackups.Resize += delegate { ResizeBackupColumns(); };
            root.Controls.Add(lvBackups, 0, 1);

            TableLayoutPanel noteLayout = new TableLayoutPanel();
            noteLayout.Dock = DockStyle.Fill;
            noteLayout.Margin = new Padding(0);
            noteLayout.ColumnCount = 4;
            noteLayout.RowCount = 1;
            noteLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 44F));
            noteLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            noteLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 96F));
            noteLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 172F));
            noteLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            root.Controls.Add(noteLayout, 0, 2);

            Label noteLabel = new Label();
            noteLabel.Text = "备注";
            noteLabel.Dock = DockStyle.Fill;
            noteLabel.TextAlign = ContentAlignment.MiddleLeft;
            noteLabel.Margin = new Padding(0, 4, 3, 3);
            noteLayout.Controls.Add(noteLabel, 0, 0);

            txtBackupNote = new TextBox();
            txtBackupNote.Dock = DockStyle.Fill;
            txtBackupNote.MaxLength = BackupHistory.MaxNoteLength;
            txtBackupNote.Margin = new Padding(3, 6, 6, 3);
            noteLayout.Controls.Add(txtBackupNote, 1, 0);

            btnSaveNote = new Button();
            btnSaveNote.Text = "保存备注";
            btnSaveNote.Dock = DockStyle.Fill;
            btnSaveNote.Height = 28;
            btnSaveNote.Margin = new Padding(3, 4, 6, 4);
            btnSaveNote.Click += SaveBackupNote_Click;
            noteLayout.Controls.Add(btnSaveNote, 2, 0);

            btnSnapshotNow = new Button();
            btnSnapshotNow.Text = "立即备份（可备注）";
            btnSnapshotNow.Dock = DockStyle.Fill;
            btnSnapshotNow.Height = 28;
            btnSnapshotNow.Margin = new Padding(3, 4, 3, 4);
            btnSnapshotNow.Click += SnapshotNow_Click;
            noteLayout.Controls.Add(btnSnapshotNow, 3, 0);

            FlowLayoutPanel actions = new FlowLayoutPanel();
            actions.Dock = DockStyle.Fill;
            actions.Margin = new Padding(0);
            actions.WrapContents = false;
            actions.Padding = new Padding(0, 4, 0, 0);
            root.Controls.Add(actions, 0, 3);

            btnRestoreSnapshot = new Button();
            btnRestoreSnapshot.Text = "恢复选中的快照";
            btnRestoreSnapshot.Width = 150;
            btnRestoreSnapshot.Height = 28;
            btnRestoreSnapshot.Margin = new Padding(3, 2, 8, 2);
            btnRestoreSnapshot.Click += RestoreSnapshot_Click;
            actions.Controls.Add(btnRestoreSnapshot);

            btnRefreshBackups = new Button();
            btnRefreshBackups.Text = "刷新列表";
            btnRefreshBackups.Width = 100;
            btnRefreshBackups.Height = 28;
            btnRefreshBackups.Margin = new Padding(3, 2, 8, 2);
            btnRefreshBackups.Click += delegate { RefreshBackupList(); };
            actions.Controls.Add(btnRefreshBackups);
        }

        private void ResizeDiagnosticColumns()
        {
            if (listDiagnostics == null || listDiagnostics.Columns.Count < 3)
                return;
            int width = listDiagnostics.ClientSize.Width
                - listDiagnostics.Columns[0].Width
                - listDiagnostics.Columns[1].Width
                - SystemInformation.VerticalScrollBarWidth
                - DpiLayout.ScaleLogical(listDiagnostics, 8);
            int minimum = DpiLayout.ScaleLogical(listDiagnostics, 180);
            if (width < minimum)
                width = minimum;
            listDiagnostics.Columns[2].Width = width;
        }

        private void ResizeBackupColumns()
        {
            if (lvBackups == null || lvBackups.Columns.Count < 4)
                return;
            int width = lvBackups.ClientSize.Width
                - lvBackups.Columns[0].Width
                - lvBackups.Columns[1].Width
                - lvBackups.Columns[2].Width
                - SystemInformation.VerticalScrollBarWidth
                - DpiLayout.ScaleLogical(lvBackups, 8);
            int minimum = DpiLayout.ScaleLogical(lvBackups, 120);
            if (width < minimum)
                width = minimum;
            lvBackups.Columns[3].Width = width;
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
            RefreshDiagnostics();
            UpdatePendingState();
        }

        private void LoadSlot_Click(object sender, EventArgs e)
        {
            if (currentPath != null && File.Exists(currentPath))
            {
                string error;
                if (LoadSlotCore(currentPath, out error))
                    SetStatus("已重新读取 " + Path.GetFileName(currentPath));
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
            RefreshDiagnostics();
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

        private void FixDiagnostics_Click(object sender, EventArgs e)
        {
            if (loadedValues == null)
                return;
            try
            {
                int repaired = ApplyDiagnosticsRepair();
                if (repaired > 0)
                {
                    SetStatus(String.Format(
                        "已将 {0} 项可修复问题填入待保存草稿，尚未写盘。",
                        repaired));
                }
                else
                {
                    MessageBox.Show(
                        this,
                        "当前没有可自动修复的问题。",
                        "无需修复",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                ShowError("无法填入修复草稿", ex.Message);
            }
        }

        private int ApplyDiagnosticsRepair()
        {
            if (loadedValues == null)
                return 0;
            CaptureDisplayedCharacterDraft();
            List<R3CharacterDraft> drafts = new List<R3CharacterDraft>();
            for (int index = 0; index < loadedValues.Characters.Count; index++)
            {
                R3CharacterId id = loadedValues.Characters[index].Definition.Id;
                drafts.Add(characterDrafts[id]);
            }

            R3RepairResult repair = R3Diagnostics.Repair(loadedValues, drafts);
            if (!repair.Changed)
                return 0;

            for (int index = 0; index < loadedValues.Characters.Count; index++)
            {
                R3CharacterId id = loadedValues.Characters[index].Definition.Id;
                characterDrafts[id] = repair.Drafts[index].Clone();
            }

            updatingControls = true;
            if (displayedCharacterId.HasValue)
                ApplyCharacterDraftToControls(displayedCharacterId.Value);
            updatingControls = false;
            RefreshDiagnostics();
            UpdatePendingState();
            return repair.RepairedCount;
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
            RefreshDiagnostics();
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
                    DestructiveDefaultButton);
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
                BackupHistory.CreateSnapshot(
                    currentPath,
                    SnapshotKind.Auto,
                    "保存前自动备份",
                    loadedBytes);
                SaveWriter.Write(proposed, currentPath, loadedBytes);
                string error;
                if (!LoadSlotCore(currentPath, out error))
                    throw new IOException("写入完成，但重新加载失败：" + error);
                SetStatus("保存成功：" + Path.GetFileName(currentPath)
                    + "（" + changes.Count.ToString() + " 项改动，已创建 .bak 与历史快照）");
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
                "用 .bak 备份覆盖当前存档？\r\n\r\n恢复前会先把当前状态另存为历史快照和 .before-restore.bak。",
                "恢复上一份存档",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,
                DestructiveDefaultButton);
            if (answer != DialogResult.Yes)
                return;

            try
            {
                BackupHistory.CreateSnapshot(
                    currentPath,
                    SnapshotKind.Auto,
                    "撤销前自动备份",
                    loadedBytes);
                SaveWriter.RestoreBackup(currentPath, loadedBytes);
                string error;
                if (!LoadSlotCore(currentPath, out error))
                    throw new IOException("恢复完成，但重新加载失败：" + error);
                SetStatus("已从 .bak 恢复；恢复前状态已存入历史快照与 .before-restore.bak。");
            }
            catch (Exception ex)
            {
                ShowError("恢复失败", ex.Message);
                UpdatePendingState();
            }
        }

        private void RefreshBackupList()
        {
            RefreshBackupList(null);
        }

        private void RefreshBackupList(string selectPath)
        {
            if (lvBackups == null)
                return;

            updatingBackupSelection = true;
            ListViewItem selectItem = null;
            try
            {
                lvBackups.BeginUpdate();
                lvBackups.Items.Clear();
                if (currentPath != null && loadedValues != null)
                {
                    List<BackupEntry> entries = BackupHistory.List(currentPath);
                    for (int index = 0; index < entries.Count; index++)
                    {
                        BackupEntry entry = entries[index];
                        ListViewItem item = new ListViewItem(
                            entry.Timestamp == DateTime.MinValue
                                ? String.Empty
                                : entry.Timestamp.ToString("yyyy-MM-dd HH:mm:ss"));
                        item.SubItems.Add(entry.KindLabel);
                        item.SubItems.Add(FormatSize(entry.Size));
                        item.SubItems.Add(entry.Note);
                        item.Tag = entry;
                        lvBackups.Items.Add(item);
                        if (selectPath != null &&
                            String.Equals(
                                entry.FilePath,
                                selectPath,
                                StringComparison.OrdinalIgnoreCase))
                        {
                            selectItem = item;
                        }
                    }
                }
                if (selectItem != null)
                {
                    selectItem.Selected = true;
                    selectItem.EnsureVisible();
                }
                lvBackups.EndUpdate();
            }
            finally
            {
                updatingBackupSelection = false;
            }

            BackupEntry selected = SelectedBackup();
            txtBackupNote.Text = selected != null ? selected.Note : String.Empty;
            UpdateHistoryButtons();
        }

        private BackupEntry SelectedBackup()
        {
            if (lvBackups == null || lvBackups.SelectedItems.Count == 0)
                return null;
            return lvBackups.SelectedItems[0].Tag as BackupEntry;
        }

        private void BackupSelection_Changed(object sender, EventArgs e)
        {
            if (updatingBackupSelection)
                return;
            BackupEntry selected = SelectedBackup();
            txtBackupNote.Text = selected != null ? selected.Note : String.Empty;
            UpdateHistoryButtons();
        }

        private void UpdateHistoryButtons()
        {
            UpdateHistoryButtons(ProcessGuard.IsGameRunning());
        }

        private void UpdateHistoryButtons(bool running)
        {
            if (btnSaveNote == null)
                return;
            BackupEntry selected = SelectedBackup();
            bool hasSave = loadedValues != null && currentPath != null;
            txtBackupNote.Enabled = selected != null;
            btnSaveNote.Enabled = selected != null;
            btnSnapshotNow.Enabled = hasSave && !running;
            btnRestoreSnapshot.Enabled = selected != null && hasSave && !running;
            btnRefreshBackups.Enabled = currentPath != null;
        }

        private void SaveBackupNote_Click(object sender, EventArgs e)
        {
            BackupEntry entry = SelectedBackup();
            if (entry == null)
            {
                MessageBox.Show(
                    this,
                    "请先在列表中选中一个快照。",
                    "没有选中快照",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }
            try
            {
                BackupHistory.SaveNote(entry.FilePath, txtBackupNote.Text);
                RefreshBackupList(entry.FilePath);
                SetStatus("已保存快照备注。");
            }
            catch (Exception ex)
            {
                ShowError("保存备注失败", ex.Message);
            }
        }

        private void SnapshotNow_Click(object sender, EventArgs e)
        {
            if (currentPath == null || loadedValues == null)
            {
                ShowWarning("没有存档", "请先读取存档。");
                return;
            }
            if (ProcessGuard.IsGameRunning())
            {
                ShowWarning("游戏正在运行", "请先关闭游戏，再创建快照。");
                UpdateProcessState();
                return;
            }

            try
            {
                BackupEntry entry = BackupHistory.CreateSnapshot(
                    currentPath,
                    SnapshotKind.Manual,
                    txtBackupNote.Text);
                RefreshBackupList(entry.FilePath);
                SetStatus("已创建手动快照（备份磁盘上的当前存档，不含未保存的界面改动）。");
            }
            catch (Exception ex)
            {
                ShowError("备份失败", ex.Message);
            }
        }

        private void RestoreSnapshot_Click(object sender, EventArgs e)
        {
            BackupEntry entry = SelectedBackup();
            if (entry == null)
            {
                MessageBox.Show(
                    this,
                    "请先在列表中选中一个快照。",
                    "没有选中快照",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }
            if (currentPath == null || loadedBytes == null)
            {
                ShowWarning("没有存档", "请先读取存档。");
                return;
            }
            if (ProcessGuard.IsGameRunning())
            {
                ShowWarning("游戏正在运行", "请先关闭游戏，再恢复快照。");
                UpdateProcessState();
                return;
            }

            try
            {
                byte[] snapshotBytes = File.ReadAllBytes(entry.FilePath);
                if (BytesEqual(snapshotBytes, loadedBytes))
                {
                    MessageBox.Show(
                        this,
                        "当前存档与该快照内容一致，无需恢复。",
                        "无需恢复",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                    return;
                }

                string notePart = String.IsNullOrEmpty(entry.Note)
                    ? String.Empty
                    : "\r\n备注：" + entry.Note;
                DialogResult answer = MessageBox.Show(
                    this,
                    "将用以下快照覆盖当前存档：\r\n"
                        + entry.Timestamp.ToString("yyyy-MM-dd HH:mm:ss")
                        + "（" + entry.KindLabel + "）" + notePart
                        + "\r\n\r\n恢复前会先把当前存档另存为新的自动快照，可再次回退。是否继续？",
                    "恢复快照",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning,
                    DestructiveDefaultButton);
                if (answer != DialogResult.Yes)
                    return;

                RestoreSnapshotResult result = BackupHistory.RestoreSnapshot(
                    currentPath,
                    entry.FilePath,
                    loadedBytes);
                if (!result.Changed)
                {
                    MessageBox.Show(
                        this,
                        "当前存档与该快照内容一致，无需恢复。",
                        "无需恢复",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                    return;
                }

                string error;
                if (!LoadSlotCore(currentPath, out error))
                    throw new IOException("恢复完成，但重新加载失败：" + error);
                RefreshBackupList(entry.FilePath);
                SetStatus("已恢复所选快照；恢复前状态已另存为自动快照。");
            }
            catch (Exception ex)
            {
                ShowError("恢复快照失败", ex.Message);
                UpdatePendingState();
            }
        }

        private static string FormatSize(long bytes)
        {
            if (bytes < 1024)
                return bytes.ToString() + " B";
            return (bytes / 1024.0).ToString("0.0") + " KB";
        }

        private static bool BytesEqual(byte[] left, byte[] right)
        {
            if (left == null || right == null || left.Length != right.Length)
                return false;
            for (int index = 0; index < left.Length; index++)
            {
                if (left[index] != right[index])
                    return false;
            }
            return true;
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
                PopulateProgress(R3Progress.Read(save));
                RefreshBackupList();
                lblSlotInfo.Text = String.Format(
                    "已读取 {0}（{1}，页 0，变量 {2}，非零 {3}）",
                    Path.GetFileName(path),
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
            RefreshDiagnostics();
            UpdatePendingState();
        }

        private void PopulateProgress(R3ProgressInfo progress)
        {
            if (progress == null)
            {
                lblProgressStage.Text = "剧情阶段 VAR210：尚未读取";
                lblProgressMap.Text = "地图编号 VAR194：尚未读取";
                lblProgressScene.Text = "当前场景索引：尚未读取";
                return;
            }

            string stageText = progress.StageValue < 0
                ? "不存在"
                : progress.StageValue.ToString() + " · " + progress.StageLabel;
            string mapText = progress.MapValue < 0
                ? "不存在"
                : progress.MapValue.ToString() + "（脚本多入口写入，只读）";
            lblProgressStage.Text = "剧情阶段 VAR210：" + stageText;
            lblProgressMap.Text = "地图编号 VAR194：" + mapText;
            lblProgressScene.Text = String.Format(
                "当前场景索引：页 {0}，序号 {1}（只读）",
                progress.ScenePage,
                progress.SceneIndex);
        }

        private void RefreshDiagnostics()
        {
            if (listDiagnostics == null)
                return;
            if (loadedValues == null)
            {
                diagnosticResult = null;
                listDiagnostics.Items.Clear();
                lblDiagnosticSummary.Text = "尚未加载存档。";
                lblDiagnosticSummary.ForeColor = SystemColors.ControlText;
                UpdateDiagnosticButtons();
                return;
            }

            CaptureDisplayedCharacterDraft();
            List<R3CharacterDraft> drafts = new List<R3CharacterDraft>();
            for (int index = 0; index < loadedValues.Characters.Count; index++)
            {
                R3CharacterId id = loadedValues.Characters[index].Definition.Id;
                drafts.Add(characterDrafts[id]);
            }

            try
            {
                diagnosticResult = R3Diagnostics.Analyze(loadedValues, drafts);
                listDiagnostics.BeginUpdate();
                try
                {
                    listDiagnostics.Items.Clear();
                    for (int index = 0; index < diagnosticResult.Issues.Count; index++)
                    {
                        R3DiagnosticIssue issue = diagnosticResult.Issues[index];
                        ListViewItem item = new ListViewItem(issue.CharacterName);
                        item.SubItems.Add(issue.ActionLabel);
                        item.SubItems.Add(issue.Message);
                        item.Tag = issue;
                        listDiagnostics.Items.Add(item);
                    }
                }
                finally
                {
                    listDiagnostics.EndUpdate();
                }

                if (diagnosticResult.Issues.Count == 0)
                {
                    lblDiagnosticSummary.Text = "体检通过：未发现可自动修复或需人工确认的问题。";
                    lblDiagnosticSummary.ForeColor = Color.DarkGreen;
                }
                else
                {
                    lblDiagnosticSummary.Text = String.Format(
                        "发现 {0} 项：可自动修复 {1} 项，需人工确认 {2} 项。",
                        diagnosticResult.Issues.Count,
                        diagnosticResult.AutoFixableCount,
                        diagnosticResult.ManualReviewCount);
                    lblDiagnosticSummary.ForeColor = diagnosticResult.AutoFixableCount > 0
                        ? Color.DarkOrange
                        : Color.Firebrick;
                }
            }
            catch (Exception ex)
            {
                diagnosticResult = null;
                listDiagnostics.Items.Clear();
                lblDiagnosticSummary.Text = "无法完成体检：" + ex.Message;
                lblDiagnosticSummary.ForeColor = Color.Firebrick;
            }
            UpdateDiagnosticButtons();
        }

        private void UpdateDiagnosticButtons()
        {
            if (btnFixDiagnostics == null)
                return;
            btnFixDiagnostics.Enabled = loadedValues != null
                && diagnosticResult != null
                && diagnosticResult.AutoFixableCount > 0;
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
            lblCharLevel.Text = String.Format("等级 VAR{0}", definition.LevelVariable);
            lblCharExp.Text = String.Format("经验 VAR{0}", definition.ExpVariable);
            lblCharHp.Text = String.Format("当前 HP VAR{0}", definition.HpVariable);
            lblCharSp.Text = String.Format("当前 SP VAR{0}", definition.SpVariable);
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
                lblPending.Text = "没有待保存改动 · 写入前请关闭游戏";
            else
                lblPending.Text = "待保存改动：" + count.ToString() + " 项 · 写入前请关闭游戏";
            lblPending.ForeColor = valid ? SystemColors.ControlText : Color.Firebrick;

            btnSave.Enabled = loadedValues != null && valid && count > 0 && !running;
            btnReset.Enabled = loadedValues != null && count > 0 && !running;
            btnRestore.Enabled = currentPath != null
                && File.Exists(currentPath + ".bak")
                && !running;
            btnLoadSlot.Enabled = !running;
            cboSlots.Enabled = !running;

            bool canUseGrowth = loadedValues != null
                && displayedCharacterId.HasValue
                && GetCharacterValues(displayedCharacterId.Value).IsPresent
                && !running;
            btnLevelUp.Enabled = canUseGrowth;
            btnLevelTo.Enabled = canUseGrowth;
            btnFillExp.Enabled = canUseGrowth;
            numTargetLevel.Enabled = canUseGrowth;
            UpdateDiagnosticButtons();
            UpdateHistoryButtons(running);
        }

        private void UpdateProcessState()
        {
            bool running = ProcessGuard.IsGameRunning();
            lblProcess.Text = running
                ? "● 游戏运行中，禁止写入"
                : "● 游戏未运行";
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
            lblSlotInfo.Text = "尚未读取存档";
            currentVariables = new List<KeyValuePair<int, ushort>>();
            txtVarFilter.Text = String.Empty;
            listVars.Items.Clear();
            updatingControls = false;
            RefreshDiagnostics();
            PopulateProgress(null);
            RefreshBackupList();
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
            RefreshDiagnostics();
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
            RefreshDiagnostics();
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

        internal int DiagnosticIssueCountForTest
        {
            get { return listDiagnostics.Items.Count; }
        }

        internal int AutoFixableIssueCountForTest
        {
            get { return diagnosticResult == null ? 0 : diagnosticResult.AutoFixableCount; }
        }

        internal bool CanFixDiagnosticsForTest
        {
            get { return btnFixDiagnostics.Enabled; }
        }

        internal int RepairDiagnosticsForTest()
        {
            return ApplyDiagnosticsRepair();
        }

        internal int BackupListCountForTest
        {
            get { return lvBackups.Items.Count; }
        }

        internal string CreateManualBackupForTest(string note)
        {
            if (currentPath == null || loadedValues == null)
                return null;
            BackupEntry entry = BackupHistory.CreateSnapshot(
                currentPath,
                SnapshotKind.Manual,
                note);
            RefreshBackupList(entry.FilePath);
            return entry.FilePath;
        }

        internal void RefreshBackupsForTest()
        {
            RefreshBackupList();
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
