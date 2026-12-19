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
    internal enum UnsavedChangesDecision
    {
        Cancel,
        Discard,
        Save
    }

    internal sealed class TrainerForm : Form
    {
        private const string AppVersion = "1.2.0";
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
        private NumericUpDown[] itemInputs = new NumericUpDown[0];
        private Button btnPartyVitalsFull;
        private Button btnMoney9999;
        private Button btnMoney50000;
        private NumericUpDown numBulkItemQuantity;
        private Button btnBulkItems;
        private ComboBox[] settingInputs = new ComboBox[0];
        private ComboBox cboEquipmentCharacter;
        private ComboBox cboEquipWeapon;
        private ComboBox cboEquipArmor;
        private Label lblShieldInfo;
        private ListView listEquipmentDetails;
        private Button btnMaxEquipment;
        private Button btnMaxEquipmentAll;
        private Label lblEquipmentNote;
        private ComboBox[] storyInputs = new ComboBox[0];
        private TextBox txtStoryDetail;
        private Label lblStoryNote;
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
        private NumericUpDown numAdvIndex;
        private NumericUpDown numAdvValue;
        private Label lblAdvCurrent;
        private Label lblAdvMeaning;
        private Label lblAdvDraft;
        private Button btnAdvRead;
        private Button btnAdvWrite;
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
        private SaveContainer loadedContainer;
        private R3LoadedValues loadedValues;
        private R3DiagnosticResult diagnosticResult;
        private int? advancedDraftIndex;
        private int advancedDraftValue;
        private List<KeyValuePair<int, ushort>> currentVariables =
            new List<KeyValuePair<int, ushort>>();
        private UnsavedChangesDecision? testUnsavedDecision;
        private Func<bool> testSaveForUnsavedPrompt;

        private sealed class SettingChoice
        {
            public int Value { get; private set; }
            public string Label { get; private set; }

            public SettingChoice(int value, string label)
            {
                Value = value;
                Label = label;
            }

            public override string ToString()
            {
                return Label;
            }
        }

        private sealed class EquipmentChoice
        {
            public int Id { get; private set; }
            public int Power { get; private set; }
            public int SpCost { get; private set; }
            public bool HasSpCost { get; private set; }
            public bool IsOriginalPlaceholder { get; private set; }
            public string Label { get; private set; }

            public EquipmentChoice(
                int id,
                int power,
                int spCost,
                bool hasSpCost,
                bool isOriginalPlaceholder,
                string label)
            {
                Id = id;
                Power = power;
                SpCost = spCost;
                HasSpCost = hasSpCost;
                IsOriginalPlaceholder = isOriginalPlaceholder;
                Label = label;
            }

            public override string ToString()
            {
                return Label;
            }
        }

        private sealed class StoryChoice
        {
            public int Value { get; private set; }
            public string Label { get; private set; }

            public StoryChoice(int value, string label)
            {
                Value = value;
                Label = label;
            }

            public override string ToString()
            {
                return Label;
            }
        }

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
            FormClosing += TrainerForm_FormClosing;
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
            BuildEquipmentPage(tabs);
            BuildStoryPage(tabs);
            BuildDiagnosticsPage(tabs);
            BuildAdvancedPage(tabs);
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
            layout.RowCount = 2;
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 252F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            basicPage.Controls.Add(layout);

            GroupBox itemGroup = new GroupBox();
            itemGroup.Text = "金钱与常用物品（数量 / 持有）";
            itemGroup.Dock = DockStyle.Fill;
            itemGroup.Margin = new Padding(0, 0, 8, 8);
            itemGroup.Padding = new Padding(10, 6, 10, 6);
            layout.Controls.Add(itemGroup, 0, 0);

            TableLayoutPanel itemFields = new TableLayoutPanel();
            itemFields.Dock = DockStyle.Fill;
            itemFields.Margin = new Padding(0);
            itemFields.Padding = new Padding(0);
            itemFields.ColumnCount = 4;
            itemFields.RowCount = 7;
            itemFields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 128F));
            itemFields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 60F));
            itemFields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 128F));
            itemFields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 60F));
            for (int row = 0; row < 7; row++)
                itemFields.RowStyles.Add(new RowStyle(SizeType.Absolute, 29F));
            itemGroup.Controls.Add(itemFields);

            Label moneyLabel = new Label();
            moneyLabel.Text = "金钱 VAR93";
            moneyLabel.Dock = DockStyle.Fill;
            moneyLabel.TextAlign = ContentAlignment.MiddleLeft;
            moneyLabel.Margin = new Padding(0, 0, 4, 0);
            itemFields.Controls.Add(moneyLabel, 0, 0);

            numMoney = new NumericUpDown();
            numMoney.Minimum = 0;
            numMoney.Maximum = 65535;
            numMoney.Dock = DockStyle.Fill;
            numMoney.Margin = new Padding(0, 3, 6, 3);
            numMoney.TextAlign = HorizontalAlignment.Right;
            numMoney.ValueChanged += Editor_ValueChanged;
            itemFields.Controls.Add(numMoney, 1, 0);
            itemFields.SetColumnSpan(numMoney, 3);

            itemInputs = new NumericUpDown[R3ItemCatalog.Items.Count];
            for (int index = 0; index < R3ItemCatalog.Items.Count; index++)
            {
                int row = 1 + index / 2;
                int labelColumn = (index % 2) * 2;
                NumericUpDown input;
                AddItemNumericField(
                    itemFields,
                    row,
                    labelColumn,
                    R3ItemCatalog.Items[index],
                    out input);
                itemInputs[index] = input;
                if (R3ItemCatalog.Items[index].VariableIndex ==
                    R3ItemCatalog.HealingHerbVariable)
                {
                    numHealingHerb = input;
                }
            }

            GroupBox settingsGroup = new GroupBox();
            settingsGroup.Text = "省时与速度（脚本实测）";
            settingsGroup.Dock = DockStyle.Fill;
            settingsGroup.Margin = new Padding(8, 0, 0, 8);
            settingsGroup.Padding = new Padding(10, 6, 10, 6);
            layout.Controls.Add(settingsGroup, 1, 0);

            TableLayoutPanel settingsFields = new TableLayoutPanel();
            settingsFields.Dock = DockStyle.Fill;
            settingsFields.Margin = new Padding(0);
            settingsFields.Padding = new Padding(0);
            settingsFields.ColumnCount = 2;
            settingsFields.RowCount = R3SettingCatalog.Settings.Count + 1;
            settingsFields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 224F));
            settingsFields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            for (int row = 0; row < R3SettingCatalog.Settings.Count; row++)
                settingsFields.RowStyles.Add(new RowStyle(SizeType.Absolute, 29F));
            settingsFields.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            settingsGroup.Controls.Add(settingsFields);

            settingInputs = new ComboBox[R3SettingCatalog.Settings.Count];
            for (int index = 0; index < R3SettingCatalog.Settings.Count; index++)
            {
                R3SettingDef definition = R3SettingCatalog.Settings[index];
                Label label = new Label();
                label.Text = String.Format(
                    "{0} VAR{1}（{2}）",
                    definition.Name,
                    definition.VariableIndex,
                    definition.IsOriginal ? "原版" : "汉化版");
                label.Dock = DockStyle.Fill;
                label.TextAlign = ContentAlignment.MiddleLeft;
                label.Margin = new Padding(0, 0, 4, 0);
                settingsFields.Controls.Add(label, 0, index);

                ComboBox combo = new ComboBox();
                combo.DropDownStyle = ComboBoxStyle.DropDownList;
                combo.Dock = DockStyle.Fill;
                combo.Margin = new Padding(0, 3, 6, 3);
                combo.SelectedIndexChanged += Setting_SelectedIndexChanged;
                settingsFields.Controls.Add(combo, 1, index);
                settingInputs[index] = combo;
            }

            Label settingNote = new Label();
            settingNote.Dock = DockStyle.Fill;
            settingNote.TextAlign = ContentAlignment.TopLeft;
            settingNote.Margin = new Padding(0, 4, 0, 0);
            settingNote.Text =
                "来源：原版营地设置 VAR31/202；VAR543–545 为目标汉化版内置菜单，不是原版日文功能。"
                + "均可在营地菜单改回；非标准原值会保留。";
            settingsFields.Controls.Add(settingNote, 0, R3SettingCatalog.Settings.Count);
            settingsFields.SetColumnSpan(settingNote, 2);

            TableLayoutPanel quickArea = new TableLayoutPanel();
            quickArea.Dock = DockStyle.Fill;
            quickArea.Margin = new Padding(0);
            quickArea.Padding = new Padding(0);
            quickArea.ColumnCount = 1;
            quickArea.RowCount = 2;
            quickArea.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            quickArea.RowStyles.Add(new RowStyle(SizeType.Absolute, 112F));
            quickArea.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.Controls.Add(quickArea, 0, 1);
            layout.SetColumnSpan(quickArea, 2);

            GroupBox quickGroup = new GroupBox();
            quickGroup.Text = "快捷草稿（只更新待保存值）";
            quickGroup.Dock = DockStyle.Fill;
            quickGroup.Margin = new Padding(0, 0, 0, 6);
            quickGroup.Padding = new Padding(10, 5, 10, 5);
            quickArea.Controls.Add(quickGroup, 0, 0);

            TableLayoutPanel quickGrid = new TableLayoutPanel();
            quickGrid.Dock = DockStyle.Fill;
            quickGrid.Margin = new Padding(0);
            quickGrid.Padding = new Padding(0);
            quickGrid.ColumnCount = 3;
            quickGrid.RowCount = 1;
            quickGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34F));
            quickGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28F));
            quickGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38F));
            quickGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            quickGroup.Controls.Add(quickGrid);

            TableLayoutPanel partySection = new TableLayoutPanel();
            partySection.Dock = DockStyle.Fill;
            partySection.Margin = new Padding(0, 0, 12, 0);
            partySection.Padding = new Padding(0);
            partySection.ColumnCount = 1;
            partySection.RowCount = 2;
            partySection.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            partySection.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F));
            partySection.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            quickGrid.Controls.Add(partySection, 0, 0);

            Label partyTitle = new Label();
            partyTitle.Text = "队伍 HP/SP（全部已入队角色）";
            partyTitle.Dock = DockStyle.Fill;
            partyTitle.TextAlign = ContentAlignment.MiddleLeft;
            partyTitle.Margin = new Padding(0);
            partySection.Controls.Add(partyTitle, 0, 0);

            btnPartyVitalsFull = new Button();
            btnPartyVitalsFull.Text = "全队 HP/SP 回满";
            btnPartyVitalsFull.Dock = DockStyle.Fill;
            btnPartyVitalsFull.Margin = new Padding(0, 3, 0, 0);
            btnPartyVitalsFull.Click += PartyVitalsFull_Click;
            partySection.Controls.Add(btnPartyVitalsFull, 0, 1);

            TableLayoutPanel moneySection = new TableLayoutPanel();
            moneySection.Dock = DockStyle.Fill;
            moneySection.Margin = new Padding(0, 0, 12, 0);
            moneySection.Padding = new Padding(0);
            moneySection.ColumnCount = 1;
            moneySection.RowCount = 2;
            moneySection.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            moneySection.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F));
            moneySection.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            quickGrid.Controls.Add(moneySection, 1, 0);

            Label moneyTitle = new Label();
            moneyTitle.Text = "金钱快捷值";
            moneyTitle.Dock = DockStyle.Fill;
            moneyTitle.TextAlign = ContentAlignment.MiddleLeft;
            moneyTitle.Margin = new Padding(0);
            moneySection.Controls.Add(moneyTitle, 0, 0);

            TableLayoutPanel moneyButtons = new TableLayoutPanel();
            moneyButtons.Dock = DockStyle.Fill;
            moneyButtons.Margin = new Padding(0);
            moneyButtons.Padding = new Padding(0);
            moneyButtons.ColumnCount = 2;
            moneyButtons.RowCount = 1;
            moneyButtons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            moneyButtons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            moneyButtons.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            moneySection.Controls.Add(moneyButtons, 0, 1);

            btnMoney9999 = new Button();
            btnMoney9999.Text = "设为 9,999";
            btnMoney9999.Dock = DockStyle.Fill;
            btnMoney9999.Margin = new Padding(0, 3, 4, 0);
            btnMoney9999.Click += MoneyPreset_Click;
            moneyButtons.Controls.Add(btnMoney9999, 0, 0);

            btnMoney50000 = new Button();
            btnMoney50000.Text = "设为 50,000";
            btnMoney50000.Dock = DockStyle.Fill;
            btnMoney50000.Margin = new Padding(4, 3, 0, 0);
            btnMoney50000.Click += MoneyPreset_Click;
            moneyButtons.Controls.Add(btnMoney50000, 1, 0);

            TableLayoutPanel itemBulkSection = new TableLayoutPanel();
            itemBulkSection.Dock = DockStyle.Fill;
            itemBulkSection.Margin = new Padding(0);
            itemBulkSection.Padding = new Padding(0);
            itemBulkSection.ColumnCount = 1;
            itemBulkSection.RowCount = 2;
            itemBulkSection.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            itemBulkSection.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F));
            itemBulkSection.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            quickGrid.Controls.Add(itemBulkSection, 2, 0);

            Label itemBulkTitle = new Label();
            itemBulkTitle.Text = "消耗品批量数量";
            itemBulkTitle.Dock = DockStyle.Fill;
            itemBulkTitle.TextAlign = ContentAlignment.MiddleLeft;
            itemBulkTitle.Margin = new Padding(0);
            itemBulkSection.Controls.Add(itemBulkTitle, 0, 0);

            TableLayoutPanel itemBulkControls = new TableLayoutPanel();
            itemBulkControls.Dock = DockStyle.Fill;
            itemBulkControls.Margin = new Padding(0);
            itemBulkControls.Padding = new Padding(0);
            itemBulkControls.ColumnCount = 3;
            itemBulkControls.RowCount = 1;
            itemBulkControls.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            itemBulkControls.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 82F));
            itemBulkControls.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            itemBulkControls.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            itemBulkSection.Controls.Add(itemBulkControls, 0, 1);

            Label itemBulkTargetLabel = new Label();
            itemBulkTargetLabel.Text = "目标";
            itemBulkTargetLabel.AutoSize = true;
            itemBulkTargetLabel.Anchor = AnchorStyles.Left;
            itemBulkTargetLabel.Margin = new Padding(0, 0, 8, 0);
            itemBulkControls.Controls.Add(itemBulkTargetLabel, 0, 0);

            numBulkItemQuantity = new NumericUpDown();
            numBulkItemQuantity.Minimum = 0;
            numBulkItemQuantity.Maximum = 65535;
            numBulkItemQuantity.Value = 99;
            numBulkItemQuantity.Dock = DockStyle.Fill;
            numBulkItemQuantity.Margin = new Padding(0, 4, 8, 4);
            numBulkItemQuantity.TextAlign = HorizontalAlignment.Right;
            itemBulkControls.Controls.Add(numBulkItemQuantity, 1, 0);

            btnBulkItems = new Button();
            btnBulkItems.Text = "批量填入";
            btnBulkItems.Dock = DockStyle.Fill;
            btnBulkItems.Margin = new Padding(0, 3, 0, 0);
            btnBulkItems.Click += BulkItems_Click;
            itemBulkControls.Controls.Add(btnBulkItems, 2, 0);

            Label bounds = new Label();
            bounds.Dock = DockStyle.Fill;
            bounds.TextAlign = ContentAlignment.TopLeft;
            bounds.Margin = new Padding(0, 0, 0, 0);
            bounds.Text =
                "快捷草稿只修改已入队角色 HP/SP、金钱与 8 项数量型战斗/回复消耗品；不会改等级、经验、装备或未入队角色。"
                + "\r\n消耗品批量操作排除超钢铁饮料、回归木、经验药水与等级露水；所有结果仍可“还原字段”，保存前照常预览和警告。"
                + "\r\n原始字段范围均为 0–65535，不静默截断；确认保存后仍生成 .bak 并原子写入。";
            quickArea.Controls.Add(bounds, 0, 1);
        }

        private void AddItemNumericField(
            TableLayoutPanel parent,
            int row,
            int labelColumn,
            R3ItemDef item,
            out NumericUpDown input)
        {
            Label label = new Label();
            label.Text = String.Format("{0} VAR{1}", item.Name, item.VariableIndex);
            label.Dock = DockStyle.Fill;
            label.TextAlign = ContentAlignment.MiddleLeft;
            label.Margin = new Padding(0, 0, 4, 0);
            parent.Controls.Add(label, labelColumn, row);

            input = new NumericUpDown();
            input.Minimum = 0;
            input.Maximum = 65535;
            input.Dock = DockStyle.Fill;
            input.Margin = new Padding(0, 3, 2, 3);
            input.TextAlign = HorizontalAlignment.Right;
            input.ValueChanged += Editor_ValueChanged;
            parent.Controls.Add(input, labelColumn + 1, row);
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

        private void BuildEquipmentPage(TabControl tabs)
        {
            TabPage equipmentPage = new TabPage("装备与属性");
            equipmentPage.Padding = new Padding(10);
            tabs.TabPages.Add(equipmentPage);

            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.Margin = new Padding(0);
            root.Padding = new Padding(0);
            root.ColumnCount = 1;
            root.RowCount = 4;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 138F));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 58F));
            equipmentPage.Controls.Add(root);

            TableLayoutPanel top = new TableLayoutPanel();
            top.Dock = DockStyle.Fill;
            top.Margin = new Padding(0);
            top.ColumnCount = 4;
            top.RowCount = 1;
            top.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 190F));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160F));
            top.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            root.Controls.Add(top, 0, 0);

            Label characterLabel = new Label();
            characterLabel.Text = "角色";
            characterLabel.AutoSize = true;
            characterLabel.Anchor = AnchorStyles.Left;
            characterLabel.Margin = new Padding(0, 0, 10, 0);
            top.Controls.Add(characterLabel, 0, 0);

            cboEquipmentCharacter = new ComboBox();
            cboEquipmentCharacter.DropDownStyle = ComboBoxStyle.DropDownList;
            cboEquipmentCharacter.Dock = DockStyle.Fill;
            cboEquipmentCharacter.Margin = new Padding(0, 5, 10, 5);
            cboEquipmentCharacter.SelectedIndexChanged += EquipmentCharacter_SelectedIndexChanged;
            top.Controls.Add(cboEquipmentCharacter, 1, 0);

            btnMaxEquipment = new Button();
            btnMaxEquipment.Text = "当前角色最高属性装备";
            btnMaxEquipment.Dock = DockStyle.Fill;
            btnMaxEquipment.Margin = new Padding(4, 4, 4, 4);
            btnMaxEquipment.Click += MaxEquipment_Click;
            top.Controls.Add(btnMaxEquipment, 2, 0);

            btnMaxEquipmentAll = new Button();
            btnMaxEquipmentAll.Text = "全员最高属性装备";
            btnMaxEquipmentAll.Dock = DockStyle.Fill;
            btnMaxEquipmentAll.Margin = new Padding(4, 4, 0, 4);
            btnMaxEquipmentAll.Click += MaxEquipment_Click;
            top.Controls.Add(btnMaxEquipmentAll, 3, 0);

            GroupBox gearGroup = new GroupBox();
            gearGroup.Text = "武器与防具（按角色过滤，只联动已核实字段）";
            gearGroup.Dock = DockStyle.Fill;
            gearGroup.Margin = new Padding(0, 0, 0, 8);
            gearGroup.Padding = new Padding(10, 4, 10, 4);
            root.Controls.Add(gearGroup, 0, 1);

            TableLayoutPanel gearLayout = new TableLayoutPanel();
            gearLayout.Dock = DockStyle.Fill;
            gearLayout.Margin = new Padding(0);
            gearLayout.Padding = new Padding(0);
            gearLayout.ColumnCount = 2;
            gearLayout.RowCount = 3;
            gearLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 82F));
            gearLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            for (int row = 0; row < 3; row++)
                gearLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
            gearGroup.Controls.Add(gearLayout);

            Label weaponLabel = new Label();
            weaponLabel.Text = "武器";
            weaponLabel.Dock = DockStyle.Fill;
            weaponLabel.TextAlign = ContentAlignment.MiddleLeft;
            weaponLabel.Margin = new Padding(0, 0, 6, 0);
            gearLayout.Controls.Add(weaponLabel, 0, 0);

            cboEquipWeapon = new ComboBox();
            cboEquipWeapon.DropDownStyle = ComboBoxStyle.DropDownList;
            cboEquipWeapon.Dock = DockStyle.Fill;
            cboEquipWeapon.Margin = new Padding(0, 4, 0, 4);
            cboEquipWeapon.SelectedIndexChanged += Weapon_SelectedIndexChanged;
            gearLayout.Controls.Add(cboEquipWeapon, 1, 0);

            Label armorLabel = new Label();
            armorLabel.Text = "防具";
            armorLabel.Dock = DockStyle.Fill;
            armorLabel.TextAlign = ContentAlignment.MiddleLeft;
            armorLabel.Margin = new Padding(0, 0, 6, 0);
            gearLayout.Controls.Add(armorLabel, 0, 1);

            cboEquipArmor = new ComboBox();
            cboEquipArmor.DropDownStyle = ComboBoxStyle.DropDownList;
            cboEquipArmor.Dock = DockStyle.Fill;
            cboEquipArmor.Margin = new Padding(0, 4, 0, 4);
            cboEquipArmor.SelectedIndexChanged += Armor_SelectedIndexChanged;
            gearLayout.Controls.Add(cboEquipArmor, 1, 1);

            Label shieldLabel = new Label();
            shieldLabel.Text = "盾牌";
            shieldLabel.Dock = DockStyle.Fill;
            shieldLabel.TextAlign = ContentAlignment.MiddleLeft;
            shieldLabel.Margin = new Padding(0, 0, 6, 0);
            gearLayout.Controls.Add(shieldLabel, 0, 2);

            lblShieldInfo = new Label();
            lblShieldInfo.Dock = DockStyle.Fill;
            lblShieldInfo.TextAlign = ContentAlignment.MiddleLeft;
            lblShieldInfo.Margin = new Padding(0, 0, 0, 0);
            lblShieldInfo.Text = "加载存档后显示盾牌信息（只读）。";
            gearLayout.Controls.Add(lblShieldInfo, 1, 2);

            listEquipmentDetails = new ListView();
            listEquipmentDetails.Dock = DockStyle.Fill;
            listEquipmentDetails.View = View.Details;
            listEquipmentDetails.FullRowSelect = true;
            listEquipmentDetails.MultiSelect = false;
            listEquipmentDetails.HideSelection = false;
            listEquipmentDetails.GridLines = true;
            listEquipmentDetails.Columns.Add("字段", 110);
            listEquipmentDetails.Columns.Add("变量", 90);
            listEquipmentDetails.Columns.Add("草稿值", 160);
            listEquipmentDetails.Columns.Add("说明/联动规则", 460);
            listEquipmentDetails.Resize += delegate { ResizeEquipmentColumns(); };
            root.Controls.Add(listEquipmentDetails, 0, 2);

            lblEquipmentNote = new Label();
            lblEquipmentNote.Dock = DockStyle.Fill;
            lblEquipmentNote.TextAlign = ContentAlignment.TopLeft;
            lblEquipmentNote.Margin = new Padding(0, 4, 0, 0);
            lblEquipmentNote.Text =
                "选择装备只自动同步已核实的联动值（武器→攻击/魔法力与必要气力，防具→防御力）；"
                + "未识别编号不进入下拉，存档原值保留。最高属性配装只填草稿，包含后期装备，可能影响剧情分支。";
            root.Controls.Add(lblEquipmentNote, 0, 3);
        }

        private void BuildStoryPage(TabControl tabs)
        {
            TabPage storyPage = new TabPage("剧情物品");
            storyPage.Padding = new Padding(10);
            tabs.TabPages.Add(storyPage);

            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.Margin = new Padding(0);
            root.Padding = new Padding(0);
            root.ColumnCount = 1;
            root.RowCount = 4;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 66F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
            storyPage.Controls.Add(root);

            Label intro = new Label();
            intro.Dock = DockStyle.Fill;
            intro.TextAlign = ContentAlignment.MiddleLeft;
            intro.Margin = new Padding(0);
            intro.Text =
                "只开放 R3 脚本已核实的剧情物品枚举；分地图/事件作用域，未知原值不会被静默改写。";
            root.Controls.Add(intro, 0, 0);

            TableLayoutPanel groups = new TableLayoutPanel();
            groups.Dock = DockStyle.Fill;
            groups.Margin = new Padding(0);
            groups.Padding = new Padding(0);
            groups.ColumnCount = 2;
            groups.RowCount = 1;
            groups.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            groups.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            groups.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            root.Controls.Add(groups, 0, 1);

            GroupBox leftGroup = new GroupBox();
            leftGroup.Text = "钥匙与通行道具（按地图/事件作用域）";
            leftGroup.Dock = DockStyle.Fill;
            leftGroup.Margin = new Padding(0, 0, 8, 8);
            leftGroup.Padding = new Padding(10, 4, 10, 6);
            groups.Controls.Add(leftGroup, 0, 0);

            TableLayoutPanel leftTable = new TableLayoutPanel();
            leftTable.Dock = DockStyle.Fill;
            leftTable.Margin = new Padding(0);
            leftTable.Padding = new Padding(0);
            leftTable.ColumnCount = 2;
            leftTable.RowCount = 8;
            leftTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 174F));
            leftTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            for (int row = 0; row < 8; row++)
                leftTable.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
            leftGroup.Controls.Add(leftTable);

            GroupBox rightGroup = new GroupBox();
            rightGroup.Text = "镜之碎片与特殊道具";
            rightGroup.Dock = DockStyle.Fill;
            rightGroup.Margin = new Padding(8, 0, 0, 8);
            rightGroup.Padding = new Padding(10, 4, 10, 6);
            groups.Controls.Add(rightGroup, 1, 0);

            TableLayoutPanel rightTable = new TableLayoutPanel();
            rightTable.Dock = DockStyle.Fill;
            rightTable.Margin = new Padding(0);
            rightTable.Padding = new Padding(0);
            rightTable.ColumnCount = 2;
            rightTable.RowCount = 5;
            rightTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 174F));
            rightTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            for (int row = 0; row < 4; row++)
                rightTable.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
            rightTable.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            rightGroup.Controls.Add(rightTable);

            storyInputs = new ComboBox[R3StoryItemCatalog.Fields.Count];
            int rightRow = 0;
            for (int index = 0; index < R3StoryItemCatalog.Fields.Count; index++)
            {
                R3StoryFieldDef definition = R3StoryItemCatalog.Fields[index];
                TableLayoutPanel target = index < 8 ? leftTable : rightTable;
                int row = index < 8 ? index : rightRow++;
                Label label = new Label();
                label.Text = String.Format(
                    "{0} VAR{1}",
                    definition.Name,
                    definition.VariableIndex);
                label.Dock = DockStyle.Fill;
                label.TextAlign = ContentAlignment.MiddleLeft;
                label.Margin = new Padding(0, 0, 4, 0);
                target.Controls.Add(label, 0, row);

                ComboBox combo = new ComboBox();
                combo.DropDownStyle = ComboBoxStyle.DropDownList;
                combo.Dock = DockStyle.Fill;
                combo.Margin = new Padding(0, 3, 4, 3);
                combo.SelectedIndexChanged += Story_SelectedIndexChanged;
                target.Controls.Add(combo, 1, row);
                storyInputs[index] = combo;
            }

            Label rightNote = new Label();
            rightNote.Dock = DockStyle.Fill;
            rightNote.TextAlign = ContentAlignment.TopLeft;
            rightNote.Margin = new Padding(0, 4, 0, 0);
            rightNote.Text =
                "高风险项在差异预览和保存前会再次确认；非标准临时状态会保留原值，不会被静默覆盖。";
            rightTable.Controls.Add(rightNote, 0, 4);
            rightTable.SetColumnSpan(rightNote, 2);

            txtStoryDetail = new TextBox();
            txtStoryDetail.Dock = DockStyle.Fill;
            txtStoryDetail.Multiline = true;
            txtStoryDetail.ReadOnly = true;
            txtStoryDetail.ScrollBars = ScrollBars.Vertical;
            txtStoryDetail.TabStop = false;
            txtStoryDetail.BackColor = SystemColors.Window;
            txtStoryDetail.Margin = new Padding(0, 4, 0, 4);
            root.Controls.Add(txtStoryDetail, 0, 2);

            lblStoryNote = new Label();
            lblStoryNote.Dock = DockStyle.Fill;
            lblStoryNote.TextAlign = ContentAlignment.TopLeft;
            lblStoryNote.Margin = new Padding(0, 4, 0, 0);
            lblStoryNote.Text =
                "所有改动先进入统一草稿和差异预览；保存含剧情物品的改动前会额外确认，默认“否”。";
            root.Controls.Add(lblStoryNote, 0, 3);
        }

        private void BuildAdvancedPage(TabControl tabs)
        {
            TabPage varsPage = new TabPage("高级变量");
            varsPage.Padding = new Padding(10);
            tabs.TabPages.Add(varsPage);

            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.Margin = new Padding(0);
            root.Padding = new Padding(0);
            root.ColumnCount = 1;
            root.RowCount = 3;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 132F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            varsPage.Controls.Add(root);

            GroupBox editGroup = new GroupBox();
            editGroup.Text = "单值编辑（页 0，写入进入统一草稿）";
            editGroup.Dock = DockStyle.Fill;
            editGroup.Margin = new Padding(0, 0, 0, 8);
            editGroup.Padding = new Padding(10, 6, 10, 6);
            root.Controls.Add(editGroup, 0, 0);

            TableLayoutPanel editLayout = new TableLayoutPanel();
            editLayout.Dock = DockStyle.Fill;
            editLayout.Margin = new Padding(0);
            editLayout.Padding = new Padding(0);
            editLayout.ColumnCount = 9;
            editLayout.RowCount = 3;
            editLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            editLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 84F));
            editLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            editLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90F));
            editLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            editLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 82F));
            editLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 82F));
            editLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140F));
            editLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            editLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
            editLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 26F));
            editLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            editGroup.Controls.Add(editLayout);

            Label indexLabel = new Label();
            indexLabel.Text = "索引";
            indexLabel.AutoSize = true;
            indexLabel.Anchor = AnchorStyles.Left;
            indexLabel.Margin = new Padding(0, 0, 6, 0);
            editLayout.Controls.Add(indexLabel, 0, 0);

            numAdvIndex = new NumericUpDown();
            numAdvIndex.Minimum = 0;
            numAdvIndex.Maximum = 65536;
            numAdvIndex.Dock = DockStyle.Fill;
            numAdvIndex.Margin = new Padding(0, 4, 8, 4);
            numAdvIndex.TextAlign = HorizontalAlignment.Right;
            numAdvIndex.ValueChanged += AdvancedIndex_Changed;
            editLayout.Controls.Add(numAdvIndex, 1, 0);

            Label currentLabel = new Label();
            currentLabel.Text = "当前值";
            currentLabel.AutoSize = true;
            currentLabel.Anchor = AnchorStyles.Left;
            currentLabel.Margin = new Padding(0, 0, 6, 0);
            editLayout.Controls.Add(currentLabel, 2, 0);

            lblAdvCurrent = new Label();
            lblAdvCurrent.Dock = DockStyle.Fill;
            lblAdvCurrent.TextAlign = ContentAlignment.MiddleLeft;
            lblAdvCurrent.Font = new Font(Font, FontStyle.Bold);
            lblAdvCurrent.Margin = new Padding(0, 0, 8, 0);
            lblAdvCurrent.Text = "--";
            editLayout.Controls.Add(lblAdvCurrent, 3, 0);

            Label newValueLabel = new Label();
            newValueLabel.Text = "新值";
            newValueLabel.AutoSize = true;
            newValueLabel.Anchor = AnchorStyles.Left;
            newValueLabel.Margin = new Padding(0, 0, 6, 0);
            editLayout.Controls.Add(newValueLabel, 4, 0);

            numAdvValue = new NumericUpDown();
            numAdvValue.Minimum = 0;
            numAdvValue.Maximum = 65535;
            numAdvValue.Dock = DockStyle.Fill;
            numAdvValue.Margin = new Padding(0, 4, 8, 4);
            numAdvValue.TextAlign = HorizontalAlignment.Right;
            editLayout.Controls.Add(numAdvValue, 5, 0);

            btnAdvRead = new Button();
            btnAdvRead.Text = "读取";
            btnAdvRead.Dock = DockStyle.Fill;
            btnAdvRead.Margin = new Padding(0, 3, 4, 3);
            btnAdvRead.Click += delegate { UpdateAdvancedSelection(true); };
            editLayout.Controls.Add(btnAdvRead, 6, 0);

            btnAdvWrite = new Button();
            btnAdvWrite.Text = "写入草稿";
            btnAdvWrite.Dock = DockStyle.Fill;
            btnAdvWrite.Margin = new Padding(0, 3, 0, 3);
            btnAdvWrite.Click += AdvancedWrite_Click;
            editLayout.Controls.Add(btnAdvWrite, 7, 0);

            lblAdvMeaning = new Label();
            lblAdvMeaning.Dock = DockStyle.Fill;
            lblAdvMeaning.TextAlign = ContentAlignment.MiddleLeft;
            lblAdvMeaning.Margin = new Padding(0);
            lblAdvMeaning.Text = "加载存档后显示已知含义与风险。";
            editLayout.Controls.Add(lblAdvMeaning, 0, 1);
            editLayout.SetColumnSpan(lblAdvMeaning, 9);

            lblAdvDraft = new Label();
            lblAdvDraft.Dock = DockStyle.Fill;
            lblAdvDraft.TextAlign = ContentAlignment.MiddleLeft;
            lblAdvDraft.Margin = new Padding(0);
            lblAdvDraft.Text = "尚无高级变量草稿。";
            editLayout.Controls.Add(lblAdvDraft, 0, 2);
            editLayout.SetColumnSpan(lblAdvDraft, 9);

            TableLayoutPanel varFilterPanel = new TableLayoutPanel();
            varFilterPanel.Dock = DockStyle.Fill;
            varFilterPanel.Margin = new Padding(0);
            varFilterPanel.ColumnCount = 2;
            varFilterPanel.RowCount = 1;
            varFilterPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            varFilterPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            varFilterPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            root.Controls.Add(varFilterPanel, 0, 1);

            Label filterLabel = new Label();
            filterLabel.Text = "筛选（索引 / 数值 / 含义）";
            filterLabel.AutoSize = true;
            filterLabel.Anchor = AnchorStyles.Left;
            filterLabel.Margin = new Padding(0, 0, 10, 0);
            varFilterPanel.Controls.Add(filterLabel, 0, 0);

            txtVarFilter = new TextBox();
            txtVarFilter.Dock = DockStyle.Fill;
            txtVarFilter.Margin = new Padding(0, 5, 0, 5);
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
            listVars.SelectedIndexChanged += VarList_SelectedIndexChanged;
            root.Controls.Add(listVars, 0, 2);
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

        private void ResizeEquipmentColumns()
        {
            if (listEquipmentDetails == null ||
                listEquipmentDetails.Columns.Count < 4)
                return;
            int width = listEquipmentDetails.ClientSize.Width
                - listEquipmentDetails.Columns[0].Width
                - listEquipmentDetails.Columns[1].Width
                - listEquipmentDetails.Columns[2].Width
                - SystemInformation.VerticalScrollBarWidth
                - DpiLayout.ScaleLogical(listEquipmentDetails, 8);
            int minimum = DpiLayout.ScaleLogical(listEquipmentDetails, 200);
            if (width < minimum)
                width = minimum;
            listEquipmentDetails.Columns[3].Width = width;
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

        private bool HasUnsavedChanges()
        {
            if (loadedValues == null)
                return false;
            try
            {
                return BuildEditorChanges().Count > 0;
            }
            catch
            {
                return true;
            }
        }

        private bool TryContinueAfterUnsavedPrompt(string action)
        {
            if (!HasUnsavedChanges())
                return true;

            bool allowSave = !ProcessGuard.IsGameRunning();
            UnsavedChangesDecision decision =
                AskUnsavedChangesDecision(action, allowSave);
            if (decision == UnsavedChangesDecision.Cancel)
                return false;
            if (decision == UnsavedChangesDecision.Discard)
                return true;

            if (!allowSave)
                return false;
            Func<bool> testSave = testSaveForUnsavedPrompt;
            if (testSave != null)
            {
                testSaveForUnsavedPrompt = null;
                return testSave();
            }
            return TrySaveChanges();
        }

        private UnsavedChangesDecision AskUnsavedChangesDecision(
            string action,
            bool allowSave)
        {
            if (testUnsavedDecision.HasValue)
            {
                UnsavedChangesDecision testDecision = testUnsavedDecision.Value;
                testUnsavedDecision = null;
                if (!allowSave && testDecision == UnsavedChangesDecision.Save)
                    return UnsavedChangesDecision.Cancel;
                return testDecision;
            }

            if (allowSave)
            {
                DialogResult result = MessageBox.Show(
                    this,
                    "当前存档有未保存的改动。\r\n\r\n"
                        + "选择“是”：先保存，再" + action + "。\r\n"
                        + "选择“否”：放弃改动并" + action + "。\r\n"
                        + "选择“取消”：留在当前界面。",
                    "未保存改动",
                    MessageBoxButtons.YesNoCancel,
                    MessageBoxIcon.Warning,
                    MessageBoxDefaultButton.Button3);
                if (result == DialogResult.Yes)
                    return UnsavedChangesDecision.Save;
                if (result == DialogResult.No)
                    return UnsavedChangesDecision.Discard;
                return UnsavedChangesDecision.Cancel;
            }

            DialogResult discard = MessageBox.Show(
                this,
                "当前存档有未保存的改动。继续" + action + "会丢弃这些改动。\r\n\r\n"
                    + "是否放弃改动并继续？",
                "未保存改动",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,
                DestructiveDefaultButton);
            return discard == DialogResult.Yes
                ? UnsavedChangesDecision.Discard
                : UnsavedChangesDecision.Cancel;
        }

        private void TrainerForm_FormClosing(
            object sender,
            FormClosingEventArgs e)
        {
            if (!TryContinueAfterUnsavedPrompt("关闭程序"))
                e.Cancel = true;
        }

        private void RestoreCurrentSlotSelection()
        {
            if (String.IsNullOrEmpty(currentPath))
                return;
            updatingControls = true;
            try
            {
                for (int index = 0; index < cboSlots.Items.Count; index++)
                {
                    R3SlotInfo slot = cboSlots.Items[index] as R3SlotInfo;
                    if (slot != null && String.Equals(
                        Path.GetFullPath(slot.FilePath),
                        Path.GetFullPath(currentPath),
                        StringComparison.OrdinalIgnoreCase))
                    {
                        cboSlots.SelectedIndex = index;
                        break;
                    }
                }
            }
            finally
            {
                updatingControls = false;
            }
            SetStatus("已取消切换存档槽。");
            UpdateProcessState();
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
                    if (!TryContinueAfterUnsavedPrompt("切换游戏目录"))
                        return;
                    txtGameDir.Text = dialog.SelectedPath;
                    LoadDirectory(dialog.SelectedPath);
                }
            }
        }

        private void Slots_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (updatingControls)
                return;
            if (!TryContinueAfterUnsavedPrompt("切换存档槽"))
            {
                RestoreCurrentSlotSelection();
                return;
            }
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
            if (!TryContinueAfterUnsavedPrompt("重新读取存档"))
                return;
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

        private void PartyVitalsFull_Click(object sender, EventArgs e)
        {
            if (loadedValues == null)
                return;
            List<string> skipped = new List<string>();
            int changed = FillPresentPartyVitals(skipped);
            if (changed > 0)
            {
                SetStatus(skipped.Count == 0
                    ? String.Format(
                        "已将 {0} 名已入队角色的 HP/SP 回满填入草稿，尚未写盘。",
                        changed)
                    : String.Format(
                        "已将 {0} 名已入队角色的 HP/SP 回满填入草稿，{1} 名因等级无效已跳过。",
                        changed,
                        skipped.Count));
            }
            else if (skipped.Count > 0)
            {
                SetStatus("没有可回满的已入队角色；请先修正体检中标记的等级问题。");
            }
            else
            {
                SetStatus("所有已入队角色的 HP/SP 草稿已经是当前等级上限。");
            }
        }

        private void MoneyPreset_Click(object sender, EventArgs e)
        {
            int target = ReferenceEquals(sender, btnMoney9999) ? 9999 : 50000;
            ApplyMoneyPreset(target);
        }

        private void BulkItems_Click(object sender, EventArgs e)
        {
            if (loadedValues == null)
                return;
            ApplyBulkItemQuantity((int)numBulkItemQuantity.Value);
        }

        private int FillPresentPartyVitals(IList<string> skipped)
        {
            if (loadedValues == null)
                return 0;
            CaptureDisplayedCharacterDraft();
            int changed = 0;
            for (int index = 0; index < loadedValues.Characters.Count; index++)
            {
                R3CharacterValues character = loadedValues.Characters[index];
                if (!character.IsPresent)
                    continue;
                R3CharacterDef definition = character.Definition;
                R3CharacterDraft draft = characterDrafts[definition.Id];
                if (draft.Level > definition.MaximumGrowthLevel)
                {
                    skipped.Add(definition.Name);
                    continue;
                }

                long hpMaximum = definition.CalculateHpMax(draft.Level);
                long spMaximum = definition.CalculateSpMax(draft.Level);
                if (hpMaximum > R3Profile.MaxUInt16 ||
                    spMaximum > R3Profile.MaxUInt16)
                {
                    skipped.Add(definition.Name);
                    continue;
                }

                int hp = (int)hpMaximum;
                int sp = (int)spMaximum;
                bool characterChanged =
                    draft.Hp != hp ||
                    draft.Sp != sp ||
                    (definition.HasStoredMaxima &&
                        (draft.StoredHpMax != hp ||
                            draft.StoredSpMax != sp));
                draft.Hp = hp;
                draft.Sp = sp;
                if (definition.HasStoredMaxima)
                {
                    draft.StoredHpMax = hp;
                    draft.StoredSpMax = sp;
                }
                if (characterChanged)
                    changed++;
            }

            if (changed > 0)
            {
                updatingControls = true;
                if (displayedCharacterId.HasValue)
                    ApplyCharacterDraftToControls(displayedCharacterId.Value);
                updatingControls = false;
                RefreshDiagnostics();
                UpdatePendingState();
            }
            return changed;
        }

        private void ApplyMoneyPreset(int target)
        {
            if (loadedValues == null)
                return;
            if (target < 0 || target > R3Profile.MaxUInt16)
                throw new ArgumentOutOfRangeException("target");
            CaptureDisplayedCharacterDraft();
            updatingControls = true;
            numMoney.Value = target;
            updatingControls = false;
            RefreshDiagnostics();
            UpdatePendingState();
            SetStatus(String.Format(
                "金钱草稿已设为 {0}，尚未写盘。",
                target));
        }

        private int ApplyBulkItemQuantity(int target)
        {
            if (loadedValues == null)
                return 0;
            if (target < 0 || target > R3Profile.MaxUInt16)
                throw new ArgumentOutOfRangeException("target");
            CaptureDisplayedCharacterDraft();
            int changed = 0;
            updatingControls = true;
            for (int index = 0; index < R3ItemCatalog.Items.Count; index++)
            {
                R3ItemDef definition = R3ItemCatalog.Items[index];
                if (!definition.SupportsBulkQuantity)
                    continue;
                if (itemInputs[index].Value != target)
                {
                    itemInputs[index].Value = target;
                    changed++;
                }
            }
            updatingControls = false;
            RefreshDiagnostics();
            UpdatePendingState();
            SetStatus(changed > 0
                ? String.Format(
                    "已将 {0} 项数量型消耗品填为 {1}，尚未写盘。",
                    changed,
                    target)
                : String.Format(
                    "8 项数量型消耗品的草稿已经是 {0}。",
                    target));
            return changed;
        }

        private void Setting_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (updatingControls || loadedValues == null)
                return;
            RefreshDiagnostics();
            UpdatePendingState();
        }

        private void EquipmentCharacter_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (updatingControls || loadedValues == null)
                return;
            CaptureDisplayedCharacterDraft();
            int selectedIndex = cboEquipmentCharacter.SelectedIndex;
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

        private void Weapon_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (updatingControls || loadedValues == null ||
                !displayedCharacterId.HasValue)
                return;
            ApplySelectedWeaponChoice();
        }

        private void Armor_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (updatingControls || loadedValues == null ||
                !displayedCharacterId.HasValue)
                return;
            ApplySelectedArmorChoice();
        }

        private void MaxEquipment_Click(object sender, EventArgs e)
        {
            if (loadedValues == null || !displayedCharacterId.HasValue)
                return;
            bool allCharacters = ReferenceEquals(sender, btnMaxEquipmentAll);
            string target = allCharacters ? "全员" : "当前角色";
            DialogResult answer = MessageBox.Show(
                this,
                String.Format(
                    "{0}最高属性配装将包含后期装备（例如魔剑卡奥斯、圣铠），可能影响剧情分支。\r\n"
                    + "只会填入待保存草稿，不会直接写盘。是否继续？",
                    target),
                "最高属性配装确认",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,
                DestructiveDefaultButton);
            if (answer != DialogResult.Yes)
                return;

            try
            {
                int changed = ApplyMaxEquipmentDrafts(allCharacters);
                if (changed > 0)
                {
                    SetStatus(String.Format(
                        "已将 {0} 名角色的最高属性装备填入待保存草稿，尚未写盘。",
                        changed));
                }
                else
                {
                    SetStatus("当前目标已经是最高的已核实装备，草稿没有变化。");
                }
            }
            catch (Exception ex)
            {
                ShowError("无法应用最高属性配装", ex.Message);
            }
        }

        private void VarFilter_Changed(object sender, EventArgs e)
        {
            RefreshVariableList();
        }

        private void Story_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (updatingControls || loadedValues == null)
                return;
            int index = Array.IndexOf(storyInputs, sender as ComboBox);
            if (index >= 0)
                UpdateStoryDetail(index);
            UpdatePendingState();
        }

        private void UpdateStoryDetail(int index)
        {
            if (loadedValues == null ||
                index < 0 ||
                index >= R3StoryItemCatalog.Fields.Count ||
                index >= storyInputs.Length)
                return;
            R3StoryFieldDef definition = R3StoryItemCatalog.Fields[index];
            StoryChoice choice = storyInputs[index].SelectedItem as StoryChoice;
            string current = choice != null ? choice.ToString() : "未识别";
            txtStoryDetail.Text =
                definition.Name + " " + definition.VariableLabel
                + " · 当前待保存：" + current + "\r\n"
                + "作用域：" + definition.ScopeDetail + "\r\n"
                + definition.Explanation
                + (definition.IsRisky
                    ? "\r\n风险提示：高风险项在预览和保存前会再次确认。"
                    : String.Empty);
        }

        private void AdvancedIndex_Changed(object sender, EventArgs e)
        {
            if (updatingControls || loadedContainer == null)
                return;
            UpdateAdvancedSelection(false);
        }

        private void VarList_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (updatingControls || loadedContainer == null)
                return;
            if (listVars.SelectedItems.Count == 0)
                return;
            object tag = listVars.SelectedItems[0].Tag;
            if (!(tag is int))
                return;
            updatingControls = true;
            numAdvIndex.Value = (int)tag;
            updatingControls = false;
            UpdateAdvancedSelection(true);
        }

        private void AdvancedWrite_Click(object sender, EventArgs e)
        {
            if (loadedValues == null || loadedContainer == null)
                return;
            try
            {
                TryApplyAdvancedDraft();
            }
            catch (Exception ex)
            {
                ShowError("无法填入高级变量草稿", ex.Message);
            }
        }

        private void UpdateAdvancedSelection(bool setNewValue)
        {
            if (loadedContainer == null || numAdvIndex == null)
                return;
            int index = (int)numAdvIndex.Value;
            try
            {
                int current = loadedContainer.GetValue(0, index);
                lblAdvCurrent.Text = current.ToString();
                string meaning = R3Profile.GetKnownLabel(index);
                lblAdvMeaning.Text = meaning.Length > 0
                    ? "已知含义：" + meaning
                    : "未知变量：没有已核实的脚本语义。";
                lblAdvMeaning.ForeColor = meaning.Length > 0
                    ? SystemColors.ControlText
                    : Color.DarkOrange;
                if (setNewValue)
                    numAdvValue.Value = current;
            }
            catch (Exception)
            {
                lblAdvCurrent.Text = "--";
                lblAdvMeaning.Text = "索引超出页 0 范围，不能读取。";
                lblAdvMeaning.ForeColor = Color.Firebrick;
                if (setNewValue)
                    numAdvValue.Value = 0;
            }
        }

        private void UpdateAdvancedDraftLabel()
        {
            if (lblAdvDraft == null)
                return;
            lblAdvDraft.Text = advancedDraftIndex.HasValue
                ? String.Format(
                    "待保存高级变量：VAR{0} = {1}",
                    advancedDraftIndex.Value,
                    advancedDraftValue)
                : "尚无高级变量草稿。";
        }

        private void TryApplyAdvancedDraft()
        {
            if (loadedValues == null || loadedContainer == null)
                return;
            List<R3FieldChange> normalChanges = BuildNormalChanges();
            int index = (int)numAdvIndex.Value;
            int value = (int)numAdvValue.Value;
            R3FieldChange change = R3Profile.BuildAdvancedVariableChange(
                loadedContainer,
                index,
                value,
                normalChanges);
            if (change == null)
            {
                advancedDraftIndex = null;
                advancedDraftValue = 0;
                SetStatus("高级变量新值与当前值一致，已清除草稿。");
            }
            else
            {
                advancedDraftIndex = index;
                advancedDraftValue = value;
                SetStatus(String.Format(
                    "高级变量 VAR{0} = {1} 已填入待保存草稿，尚未写盘。",
                    index,
                    value));
            }
            UpdateAdvancedDraftLabel();
            UpdatePendingState();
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
            TrySaveChanges();
        }

        private bool TrySaveChanges()
        {
            if (loadedValues == null || currentPath == null)
                return false;
            if (ProcessGuard.IsGameRunning())
            {
                ShowWarning("游戏正在运行", "检测到 RANCE3 正在运行。请先关闭游戏，再保存存档。");
                UpdateProcessState();
                return false;
            }

            List<R3FieldChange> changes;
            try
            {
                changes = BuildEditorChanges();
            }
            catch (Exception ex)
            {
                ShowError("字段无效", ex.Message);
                return false;
            }

            if (changes.Count == 0)
            {
                MessageBox.Show(
                    this,
                    "界面数值与当前存档一致，没有需要写入的改动。",
                    "没有改动",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return true;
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
                    return false;
            }

            if (ContainsStoryItemChange(changes))
            {
                DialogResult storyAnswer = MessageBox.Show(
                    this,
                    "检测到剧情物品改动，可能影响任务流程、门锁或剧情分支。\r\n"
                    + "仍要继续到改动预览吗？",
                    "剧情物品确认",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning,
                    DestructiveDefaultButton);
                if (storyAnswer != DialogResult.Yes)
                    return false;
            }

            using (ChangePreviewDialog preview = new ChangePreviewDialog(currentPath, changes))
            {
                if (preview.ShowDialog(this) != DialogResult.OK)
                {
                    SetStatus("已取消写入，当前存档未改动。");
                    return false;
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
                return true;
            }
            catch (Exception ex)
            {
                ShowError("保存失败", ex.Message);
                UpdatePendingState();
                return false;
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
            try
            {
                SaveWriter.ValidateBackupFile(currentPath);
            }
            catch (Exception ex)
            {
                ShowError("备份文件无效", ex.Message);
                return;
            }

            string dirtyPart = HasUnsavedChanges()
                ? "\r\n\r\n当前界面有未保存改动，继续将丢弃这些改动。"
                : String.Empty;
            DialogResult answer = MessageBox.Show(
                this,
                "用 .bak 备份覆盖当前存档？\r\n\r\n恢复前会先把当前状态另存为历史快照和 .before-restore.bak。"
                    + dirtyPart,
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
                        item.SubItems.Add(entry.IsValid ? entry.KindLabel : "损坏");
                        item.SubItems.Add(FormatSize(entry.Size));
                        item.SubItems.Add(entry.IsValid
                            ? entry.Note
                            : "无法读取：" + entry.ValidationError);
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
            txtBackupNote.Enabled = selected != null && selected.IsValid;
            btnSaveNote.Enabled = selected != null && selected.IsValid;
            btnSnapshotNow.Enabled = hasSave && !running;
            btnRestoreSnapshot.Enabled =
                selected != null && selected.IsValid && hasSave && !running;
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
            if (!entry.IsValid)
            {
                ShowError("快照损坏", "该快照已损坏，不能编辑备注。");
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
            if (!entry.IsValid)
            {
                ShowError("快照损坏", "该快照已损坏，无法安全恢复。");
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
                if (BackupHistory.IsCurrentSaveEqualToSnapshot(
                    currentPath,
                    entry.FilePath))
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
                string dirtyPart = HasUnsavedChanges()
                    ? "\r\n\r\n当前界面有未保存改动，继续将丢弃这些改动。"
                    : String.Empty;
                DialogResult answer = MessageBox.Show(
                    this,
                    "将用以下快照覆盖当前存档：\r\n"
                        + entry.Timestamp.ToString("yyyy-MM-dd HH:mm:ss")
                        + "（" + entry.KindLabel + "）" + notePart
                        + "\r\n\r\n恢复前会先把当前存档另存为新的自动快照，可再次回退。"
                        + dirtyPart + "\r\n\r\n是否继续？",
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
                loadedContainer = save;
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
            for (int index = 0; index < itemInputs.Length; index++)
                itemInputs[index].Value = values.Items[index];
            numBulkItemQuantity.Value = 99;
            PopulateSettingInputs(values);
            PopulateStoryInputs(values);
            advancedDraftIndex = null;
            advancedDraftValue = 0;
            numAdvIndex.Maximum = Math.Max(0, values.PageZeroValueCount - 1);
            numAdvIndex.Value = 0;
            numAdvValue.Value = 0;
            UpdateAdvancedSelection(true);
            UpdateAdvancedDraftLabel();
            characterDrafts.Clear();
            cboCharacter.Items.Clear();
            cboEquipmentCharacter.Items.Clear();
            for (int index = 0; index < values.Characters.Count; index++)
            {
                R3CharacterValues character = values.Characters[index];
                characterDrafts.Add(character.Definition.Id, character.ToDraft());
                cboCharacter.Items.Add(character.Definition);
                cboEquipmentCharacter.Items.Add(character.Definition);
            }
            if (cboCharacter.Items.Count > 0)
            {
                cboCharacter.SelectedIndex = 0;
                cboEquipmentCharacter.SelectedIndex = 0;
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

        private void PopulateSettingInputs(R3LoadedValues values)
        {
            for (int index = 0; index < settingInputs.Length; index++)
            {
                ComboBox combo = settingInputs[index];
                R3SettingDef definition = R3SettingCatalog.Settings[index];
                int currentValue = values.Settings[index];
                combo.Items.Clear();
                int selectedIndex = -1;
                for (int optionIndex = 0;
                    optionIndex < definition.Options.Count;
                    optionIndex++)
                {
                    R3SettingOption option = definition.Options[optionIndex];
                    combo.Items.Add(new SettingChoice(option.Value, option.Label));
                    if (option.Value == currentValue)
                        selectedIndex = combo.Items.Count - 1;
                }
                if (selectedIndex < 0)
                {
                    combo.Items.Insert(
                        0,
                        new SettingChoice(
                            currentValue,
                            String.Format("原值 {0}（保持）", currentValue)));
                    selectedIndex = 0;
                }
                combo.SelectedIndex = selectedIndex;
            }
        }

        private void PopulateStoryInputs(R3LoadedValues values)
        {
            for (int index = 0; index < storyInputs.Length; index++)
            {
                ComboBox combo = storyInputs[index];
                R3StoryFieldDef definition = R3StoryItemCatalog.Fields[index];
                int currentValue = values.StoryItems[index];
                combo.Items.Clear();
                int selectedIndex = -1;
                for (int optionIndex = 0;
                    optionIndex < definition.Options.Count;
                    optionIndex++)
                {
                    R3StoryOption option = definition.Options[optionIndex];
                    combo.Items.Add(new StoryChoice(option.Value, option.ToString()));
                    if (option.Value == currentValue)
                        selectedIndex = combo.Items.Count - 1;
                }
                if (selectedIndex < 0)
                {
                    combo.Items.Insert(
                        0,
                        new StoryChoice(
                            currentValue,
                            String.Format(
                                "未识别原值 {0}（保持原值）",
                                currentValue)));
                    selectedIndex = 0;
                }
                combo.SelectedIndex = selectedIndex;
            }
            if (storyInputs.Length > 0)
                UpdateStoryDetail(0);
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
            cboCharacter.SelectedIndex = (int)id;
            cboEquipmentCharacter.SelectedIndex = (int)id;
            lblCharLevel.Text = String.Format("等级 VAR{0}", definition.LevelVariable);
            lblCharExp.Text = String.Format("经验 VAR{0}", definition.ExpVariable);
            lblCharHp.Text = String.Format("当前 HP VAR{0}", definition.HpVariable);
            lblCharSp.Text = String.Format("当前 SP VAR{0}", definition.SpVariable);
            numCharLevel.Value = draft.Level;
            numCharExp.Value = draft.Exp;
            numCharHp.Value = draft.Hp;
            numCharSp.Value = draft.Sp;
            numTargetLevel.Value = draft.Level < 65535 ? draft.Level + 1 : draft.Level;
            PopulateWeaponChoices(id);
            PopulateArmorChoices(id);
            RefreshCharacterSummary(id);
            RefreshEquipmentSummary(id);
            lblGrowthMessage.Text = values.IsPresent
                ? "可使用成长助手；操作结果会进入待保存草稿。"
                : "该角色当前未入队，成长助手已禁用；仍可手动编辑字段。";
        }

        private void PopulateWeaponChoices(R3CharacterId id)
        {
            R3CharacterValues original = GetCharacterValues(id);
            R3CharacterDraft draft = characterDrafts[id];
            R3CharacterDef definition = original.Definition;
            R3CharacterEquipmentCatalog catalog = R3EquipmentCatalog.Get(id);

            cboEquipWeapon.Items.Clear();
            int selectedIndex = -1;
            R3EquipmentOption originalOption = original.WeaponId == 0
                ? null
                : catalog.FindWeapon(original.WeaponId);
            if (original.WeaponId == 0 || originalOption == null)
            {
                string placeholder = original.WeaponId == 0
                    ? "无 / 未识别（保持存档原值 0）"
                    : "未识别（保持存档原值）";
                cboEquipWeapon.Items.Add(new EquipmentChoice(
                    original.WeaponId,
                    0,
                    0,
                    false,
                    true,
                    placeholder));
                if (catalog.FindWeapon(draft.WeaponId) == null)
                    selectedIndex = 0;
            }

            for (int index = 0; index < catalog.Weapons.Count; index++)
            {
                R3EquipmentOption option = catalog.Weapons[index];
                string label = String.Format(
                    "{0}（{1} {2}",
                    option.Name,
                    definition.WeaponPowerName,
                    option.Power);
                if (definition.HasWeaponSpCost)
                {
                    label += option.HasSpCost
                        ? String.Format(" / 气力 {0}", option.SpCost)
                        : " / 气力未核实";
                }
                label += "）";
                cboEquipWeapon.Items.Add(new EquipmentChoice(
                    option.Id,
                    option.Power,
                    option.SpCost,
                    option.HasSpCost,
                    false,
                    label));
                if (draft.WeaponId == option.Id)
                    selectedIndex = cboEquipWeapon.Items.Count - 1;
            }

            if (selectedIndex < 0)
            {
                cboEquipWeapon.Items.Insert(
                    0,
                    new EquipmentChoice(
                        draft.WeaponId,
                        draft.WeaponPower,
                        draft.WeaponSpCost.HasValue ? draft.WeaponSpCost.Value : 0,
                        draft.WeaponSpCost.HasValue,
                        true,
                        "未识别（保持草稿原值）"));
                selectedIndex = 0;
            }
            cboEquipWeapon.SelectedIndex = selectedIndex;
        }

        private void PopulateArmorChoices(R3CharacterId id)
        {
            R3CharacterValues original = GetCharacterValues(id);
            R3CharacterDraft draft = characterDrafts[id];
            R3CharacterEquipmentCatalog catalog = R3EquipmentCatalog.Get(id);

            cboEquipArmor.Items.Clear();
            int selectedIndex = -1;
            R3EquipmentOption originalOption = original.ArmorId == 0
                ? null
                : catalog.FindArmor(original.ArmorId);
            if (original.ArmorId == 0 || originalOption == null)
            {
                string placeholder = original.ArmorId == 0
                    ? "无 / 未识别（保持存档原值 0）"
                    : "未识别（保持存档原值）";
                cboEquipArmor.Items.Add(new EquipmentChoice(
                    original.ArmorId,
                    0,
                    0,
                    false,
                    true,
                    placeholder));
                if (catalog.FindArmor(draft.ArmorId) == null)
                    selectedIndex = 0;
            }

            for (int index = 0; index < catalog.Armors.Count; index++)
            {
                R3EquipmentOption option = catalog.Armors[index];
                string label = String.Format(
                    "{0}（防御力 {1}）",
                    option.Name,
                    option.Power);
                cboEquipArmor.Items.Add(new EquipmentChoice(
                    option.Id,
                    option.Power,
                    option.SpCost,
                    option.HasSpCost,
                    false,
                    label));
                if (draft.ArmorId == option.Id)
                    selectedIndex = cboEquipArmor.Items.Count - 1;
            }

            if (selectedIndex < 0)
            {
                cboEquipArmor.Items.Insert(
                    0,
                    new EquipmentChoice(
                        draft.ArmorId,
                        draft.ArmorDefense,
                        0,
                        false,
                        true,
                        "未识别（保持草稿原值）"));
                selectedIndex = 0;
            }
            cboEquipArmor.SelectedIndex = selectedIndex;
        }

        private void ApplySelectedWeaponChoice()
        {
            if (loadedValues == null || !displayedCharacterId.HasValue)
                return;
            EquipmentChoice choice = cboEquipWeapon.SelectedItem as EquipmentChoice;
            if (choice == null)
                return;

            R3CharacterId id = displayedCharacterId.Value;
            R3CharacterValues original = GetCharacterValues(id);
            R3CharacterDraft draft = characterDrafts[id];
            R3CharacterDef definition = original.Definition;
            if (choice.IsOriginalPlaceholder)
            {
                draft.WeaponId = original.WeaponId;
                draft.WeaponPower = original.WeaponPower;
                if (definition.HasWeaponSpCost)
                    draft.WeaponSpCost = original.WeaponSpCost;
            }
            else
            {
                draft.WeaponId = choice.Id;
                draft.WeaponPower = choice.Power;
                if (definition.HasWeaponSpCost && choice.HasSpCost)
                    draft.WeaponSpCost = choice.SpCost;
            }
            RefreshCharacterSummary(id);
            RefreshEquipmentSummary(id);
            RefreshDiagnostics();
            UpdatePendingState();
        }

        private void ApplySelectedArmorChoice()
        {
            if (loadedValues == null || !displayedCharacterId.HasValue)
                return;
            EquipmentChoice choice = cboEquipArmor.SelectedItem as EquipmentChoice;
            if (choice == null)
                return;

            R3CharacterId id = displayedCharacterId.Value;
            R3CharacterValues original = GetCharacterValues(id);
            R3CharacterDraft draft = characterDrafts[id];
            if (choice.IsOriginalPlaceholder)
            {
                draft.ArmorId = original.ArmorId;
                draft.ArmorDefense = original.ArmorDefense;
            }
            else
            {
                draft.ArmorId = choice.Id;
                draft.ArmorDefense = choice.Power;
            }
            RefreshCharacterSummary(id);
            RefreshEquipmentSummary(id);
            RefreshDiagnostics();
            UpdatePendingState();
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

        private void RefreshEquipmentSummary(R3CharacterId id)
        {
            if (listEquipmentDetails == null || loadedValues == null)
                return;

            R3CharacterValues original = GetCharacterValues(id);
            R3CharacterDraft draft = characterDrafts[id];
            R3CharacterDef definition = original.Definition;
            R3CharacterEquipmentCatalog catalog = R3EquipmentCatalog.Get(id);
            R3EquipmentOption weapon = draft.WeaponId == 0
                ? null
                : catalog.FindWeapon(draft.WeaponId);
            R3EquipmentOption armor = draft.ArmorId == 0
                ? null
                : catalog.FindArmor(draft.ArmorId);

            listEquipmentDetails.BeginUpdate();
            try
            {
                listEquipmentDetails.Items.Clear();

                string weaponNote = weapon != null
                    ? "已核实选项；选择时只同步已确认联动字段。"
                    : (draft.WeaponId == 0
                        ? "无 / 未设置；保持原值，不自动联动。"
                        : "未识别编号；保留原值，不自动联动。");
                AddEquipmentDetailRow(
                    "武器",
                    "VAR" + definition.WeaponVariable,
                    FormatEquipmentId(draft.WeaponId, weapon == null ? null : weapon.Name),
                    weaponNote);

                string powerNote;
                if (weapon == null)
                {
                    powerNote = "没有已核实武器时无联动依据。";
                }
                else
                {
                    powerNote = String.Format(
                        "规则值 {0}{1}",
                        weapon.Power,
                        draft.WeaponPower == weapon.Power
                            ? "（已一致）"
                            : "（不一致，体检可同步）");
                }
                AddEquipmentDetailRow(
                    definition.WeaponPowerName,
                    "VAR" + definition.WeaponPowerVariable,
                    draft.WeaponPower.ToString(),
                    powerNote);

                if (definition.HasWeaponSpCost)
                {
                    int spCost = draft.WeaponSpCost.HasValue
                        ? draft.WeaponSpCost.Value
                        : (original.WeaponSpCost.HasValue
                            ? original.WeaponSpCost.Value
                            : 0);
                    string spNote;
                    if (weapon == null)
                    {
                        spNote = "没有已核实武器时无联动依据。";
                    }
                    else if (!weapon.HasSpCost)
                    {
                        spNote = "该武器必要气力联动未核实；不会自动改写。";
                    }
                    else
                    {
                        spNote = String.Format(
                            "规则值 {0}{1}",
                            weapon.SpCost,
                            spCost == weapon.SpCost
                                ? "（已一致）"
                                : "（不一致，体检可同步）");
                    }
                    AddEquipmentDetailRow(
                        "必要气力",
                        "VAR" + definition.WeaponSpCostVariable,
                        spCost.ToString(),
                        spNote);
                }

                string armorNote = armor != null
                    ? "已核实选项；选择时同步防御力。"
                    : (draft.ArmorId == 0
                        ? "无 / 未设置；保持原值，不自动联动。"
                        : "未识别编号；保留原值，不自动联动。");
                AddEquipmentDetailRow(
                    "防具",
                    "VAR" + definition.ArmorVariable,
                    FormatEquipmentId(draft.ArmorId, armor == null ? null : armor.Name),
                    armorNote);

                string defenseNote = armor == null
                    ? "没有已核实防具时无联动依据。"
                    : String.Format(
                        "规则值 {0}{1}",
                        armor.Power,
                        draft.ArmorDefense == armor.Power
                            ? "（已一致）"
                            : "（不一致，体检可同步）");
                AddEquipmentDetailRow(
                    "防御力",
                    "VAR" + definition.ArmorDefenseVariable,
                    draft.ArmorDefense.ToString(),
                    defenseNote);

                if (definition.HasShield)
                {
                    int shieldId = original.ShieldId.HasValue
                        ? original.ShieldId.Value
                        : 0;
                    string shieldName = R3EquipmentCatalog.GetShieldName(shieldId);
                    string shieldValue = shieldId == 0
                        ? "0（无 / 未识别）"
                        : String.Format(
                            "{0}（编号 {1}）",
                            shieldName == null ? "未识别" : shieldName,
                            shieldId);
                    AddEquipmentDetailRow(
                        "盾牌",
                        "VAR" + definition.ShieldVariable,
                        shieldValue,
                        "只读；剧情脚本会读取并分支判断。");
                    lblShieldInfo.Text = String.Format(
                        "{0} · VAR{1}（只读）",
                        shieldValue,
                        definition.ShieldVariable);
                }
                else
                {
                    lblShieldInfo.Text = "该角色没有已确认的盾牌字段（只读）。";
                }
            }
            finally
            {
                listEquipmentDetails.EndUpdate();
                ResizeEquipmentColumns();
            }
        }

        private void AddEquipmentDetailRow(
            string field,
            string variable,
            string value,
            string note)
        {
            ListViewItem item = new ListViewItem(field);
            item.SubItems.Add(variable);
            item.SubItems.Add(value);
            item.SubItems.Add(note);
            listEquipmentDetails.Items.Add(item);
        }

        private static string FormatEquipmentId(int id, string name)
        {
            if (id == 0)
                return "0（无 / 未设置）";
            if (String.IsNullOrEmpty(name))
                return String.Format("未识别（{0}）", id);
            return String.Format("{0}（编号 {1}）", name, id);
        }

        private int ApplyMaxEquipmentDrafts(bool allCharacters)
        {
            if (loadedValues == null)
                return 0;
            CaptureDisplayedCharacterDraft();

            int changedCharacters = 0;
            for (int index = 0; index < loadedValues.Characters.Count; index++)
            {
                R3CharacterValues original = loadedValues.Characters[index];
                R3CharacterId id = original.Definition.Id;
                if (!allCharacters &&
                    (!displayedCharacterId.HasValue ||
                        displayedCharacterId.Value != id))
                {
                    continue;
                }

                R3CharacterDraft draft = characterDrafts[id];
                R3CharacterDef definition = original.Definition;
                R3CharacterEquipmentCatalog catalog = R3EquipmentCatalog.Get(id);
                bool changed = false;

                R3EquipmentOption weapon = catalog.GetHighestPowerWeapon();
                if (weapon != null)
                {
                    if (draft.WeaponId != weapon.Id)
                    {
                        draft.WeaponId = weapon.Id;
                        changed = true;
                    }
                    if (draft.WeaponPower != weapon.Power)
                    {
                        draft.WeaponPower = weapon.Power;
                        changed = true;
                    }
                    if (definition.HasWeaponSpCost && weapon.HasSpCost)
                    {
                        int currentSpCost = draft.WeaponSpCost.HasValue
                            ? draft.WeaponSpCost.Value
                            : (original.WeaponSpCost.HasValue
                                ? original.WeaponSpCost.Value
                                : 0);
                        if (currentSpCost != weapon.SpCost)
                        {
                            draft.WeaponSpCost = weapon.SpCost;
                            changed = true;
                        }
                    }
                }

                R3EquipmentOption armor = catalog.GetHighestDefenseArmor();
                if (armor != null)
                {
                    if (draft.ArmorId != armor.Id)
                    {
                        draft.ArmorId = armor.Id;
                        changed = true;
                    }
                    if (draft.ArmorDefense != armor.Power)
                    {
                        draft.ArmorDefense = armor.Power;
                        changed = true;
                    }
                }

                if (changed)
                    changedCharacters++;
            }

            if (changedCharacters > 0)
            {
                updatingControls = true;
                if (displayedCharacterId.HasValue)
                    ApplyCharacterDraftToControls(displayedCharacterId.Value);
                updatingControls = false;
                RefreshDiagnostics();
                UpdatePendingState();
            }
            return changedCharacters;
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
                    string meaning = label.Length == 0 ? "未知变量（无已核实语义）" : label;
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
                    item.Tag = value.Key;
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
            List<R3FieldChange> changes = BuildNormalChanges();
            if (advancedDraftIndex.HasValue && loadedContainer != null)
            {
                R3FieldChange advanced = R3Profile.BuildAdvancedVariableChange(
                    loadedContainer,
                    advancedDraftIndex.Value,
                    advancedDraftValue,
                    changes);
                if (advanced != null)
                    changes.Add(advanced);
            }
            return changes;
        }

        private List<R3FieldChange> BuildNormalChanges()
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
            List<int> itemDrafts = new List<int>();
            for (int index = 0; index < itemInputs.Length; index++)
                itemDrafts.Add((int)itemInputs[index].Value);
            List<int> settingDrafts = new List<int>();
            for (int index = 0; index < settingInputs.Length; index++)
            {
                SettingChoice choice =
                    settingInputs[index].SelectedItem as SettingChoice;
                settingDrafts.Add(
                    choice != null
                        ? choice.Value
                        : loadedValues.Settings[index]);
            }
            List<int> storyDrafts = new List<int>();
            for (int index = 0; index < storyInputs.Length; index++)
            {
                StoryChoice choice =
                    storyInputs[index].SelectedItem as StoryChoice;
                storyDrafts.Add(
                    choice != null
                        ? choice.Value
                        : loadedValues.StoryItems[index]);
            }
            return R3Profile.BuildAllChanges(
                loadedValues,
                (int)numMoney.Value,
                itemDrafts,
                settingDrafts,
                storyDrafts,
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
            bool editorEnabled = loadedValues != null && !running;
            btnMaxEquipment.Enabled =
                editorEnabled && displayedCharacterId.HasValue;
            btnMaxEquipmentAll.Enabled = editorEnabled;
            cboEquipmentCharacter.Enabled = editorEnabled;
            cboEquipWeapon.Enabled =
                editorEnabled && displayedCharacterId.HasValue;
            cboEquipArmor.Enabled =
                editorEnabled && displayedCharacterId.HasValue;
            btnPartyVitalsFull.Enabled = editorEnabled;
            btnMoney9999.Enabled = editorEnabled;
            btnMoney50000.Enabled = editorEnabled;
            numBulkItemQuantity.Enabled = editorEnabled;
            btnBulkItems.Enabled = editorEnabled;
            for (int index = 0; index < storyInputs.Length; index++)
                storyInputs[index].Enabled = editorEnabled;
            numAdvIndex.Enabled = editorEnabled;
            numAdvValue.Enabled = editorEnabled;
            btnAdvRead.Enabled = editorEnabled;
            btnAdvWrite.Enabled = editorEnabled;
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

        private static bool ContainsStoryItemChange(
            IList<R3FieldChange> changes)
        {
            for (int index = 0; index < changes.Count; index++)
            {
                if (changes[index].Field == R3FieldId.StoryItem ||
                    R3StoryItemCatalog.FindByVariable(
                        changes[index].VariableIndex) != null)
                    return true;
            }
            return false;
        }

        private void ClearLoadedSlot()
        {
            currentPath = null;
            loadedBytes = null;
            loadedContainer = null;
            loadedValues = null;
            displayedCharacterId = null;
            advancedDraftIndex = null;
            advancedDraftValue = 0;
            characterDrafts.Clear();
            updatingControls = true;
            numMoney.Value = 0;
            for (int index = 0; index < itemInputs.Length; index++)
                itemInputs[index].Value = 0;
            numBulkItemQuantity.Value = 99;
            for (int index = 0; index < settingInputs.Length; index++)
                settingInputs[index].Items.Clear();
            for (int index = 0; index < storyInputs.Length; index++)
                storyInputs[index].Items.Clear();
            if (txtStoryDetail != null)
                txtStoryDetail.Text = String.Empty;
            numAdvIndex.Maximum = 65536;
            numAdvIndex.Value = 0;
            numAdvValue.Value = 0;
            lblAdvCurrent.Text = "--";
            lblAdvMeaning.Text = "加载存档后显示已知含义与风险。";
            lblAdvMeaning.ForeColor = SystemColors.ControlText;
            lblAdvDraft.Text = "尚无高级变量草稿。";
            cboCharacter.Items.Clear();
            cboEquipmentCharacter.Items.Clear();
            cboEquipWeapon.Items.Clear();
            cboEquipArmor.Items.Clear();
            lblShieldInfo.Text = "加载存档后显示盾牌信息（只读）。";
            if (listEquipmentDetails != null)
                listEquipmentDetails.Items.Clear();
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

        internal bool HasUnsavedChangesForTest()
        {
            return HasUnsavedChanges();
        }

        internal void SetUnsavedDecisionForTest(UnsavedChangesDecision decision)
        {
            testUnsavedDecision = decision;
        }

        internal void SetSaveForUnsavedPromptForTest(Func<bool> saveHandler)
        {
            testSaveForUnsavedPrompt = saveHandler;
        }

        internal void ReloadForTest()
        {
            LoadSlot_Click(null, EventArgs.Empty);
        }

        internal bool SimulateFormClosingForTest()
        {
            FormClosingEventArgs args = new FormClosingEventArgs(
                CloseReason.UserClosing,
                false);
            TrainerForm_FormClosing(this, args);
            return args.Cancel;
        }

        internal string SelectedSlotFileNameForTest
        {
            get
            {
                R3SlotInfo slot = cboSlots.SelectedItem as R3SlotInfo;
                return slot == null ? String.Empty : slot.FileName;
            }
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

        internal void SetItemValueForTest(int itemIndex, int value)
        {
            if (loadedValues == null ||
                itemIndex < 0 || itemIndex >= itemInputs.Length)
                return;
            CaptureDisplayedCharacterDraft();
            updatingControls = true;
            itemInputs[itemIndex].Value = value;
            updatingControls = false;
            RefreshDiagnostics();
            UpdatePendingState();
        }

        internal int ApplyBulkItemQuantityForTest(int target)
        {
            return ApplyBulkItemQuantity(target);
        }

        internal int ItemValueForTest(int itemIndex)
        {
            if (itemIndex < 0 || itemIndex >= itemInputs.Length)
                return -1;
            return (int)itemInputs[itemIndex].Value;
        }

        internal int FillPartyVitalsForTest(out string skippedNames)
        {
            List<string> skipped = new List<string>();
            int changed = FillPresentPartyVitals(skipped);
            skippedNames = String.Join("、", skipped.ToArray());
            return changed;
        }

        internal int CharacterDraftHpForTest(R3CharacterId id)
        {
            return characterDrafts[id].Hp;
        }

        internal int CharacterDraftSpForTest(R3CharacterId id)
        {
            return characterDrafts[id].Sp;
        }

        internal void ApplyMoneyPresetForTest(int target)
        {
            ApplyMoneyPreset(target);
        }

        internal void SetSettingValueForTest(int settingIndex, int value)
        {
            if (loadedValues == null ||
                settingIndex < 0 || settingIndex >= settingInputs.Length)
                return;
            ComboBox combo = settingInputs[settingIndex];
            int selectedIndex = -1;
            for (int index = 0; index < combo.Items.Count; index++)
            {
                SettingChoice choice = combo.Items[index] as SettingChoice;
                if (choice != null && choice.Value == value)
                {
                    selectedIndex = index;
                    break;
                }
            }
            if (selectedIndex < 0)
            {
                combo.Items.Insert(
                    0,
                    new SettingChoice(
                        value,
                        String.Format("原值 {0}（保持）", value)));
                selectedIndex = 0;
            }
            updatingControls = true;
            combo.SelectedIndex = selectedIndex;
            updatingControls = false;
            RefreshDiagnostics();
            UpdatePendingState();
        }

        internal void SetStoryValueForTest(int storyIndex, int value)
        {
            if (loadedValues == null ||
                storyIndex < 0 ||
                storyIndex >= storyInputs.Length)
                return;
            ComboBox combo = storyInputs[storyIndex];
            int selectedIndex = -1;
            for (int index = 0; index < combo.Items.Count; index++)
            {
                StoryChoice choice = combo.Items[index] as StoryChoice;
                if (choice != null && choice.Value == value)
                {
                    selectedIndex = index;
                    break;
                }
            }
            if (selectedIndex < 0)
            {
                combo.Items.Insert(
                    0,
                    new StoryChoice(
                        value,
                        String.Format("测试值 {0}（保持）", value)));
                selectedIndex = 0;
            }
            updatingControls = true;
            combo.SelectedIndex = selectedIndex;
            updatingControls = false;
            UpdateStoryDetail(storyIndex);
            RefreshDiagnostics();
            UpdatePendingState();
        }

        internal void SetAdvancedVariableForTest(int variableIndex, int value)
        {
            if (loadedValues == null || loadedContainer == null)
                return;
            updatingControls = true;
            numAdvIndex.Value = variableIndex;
            numAdvValue.Value = value;
            updatingControls = false;
            UpdateAdvancedSelection(false);
            TryApplyAdvancedDraft();
        }

        internal void SelectWeaponForTest(R3CharacterId id, int weaponId)
        {
            if (loadedValues == null)
                return;
            CaptureDisplayedCharacterDraft();
            updatingControls = true;
            displayedCharacterId = id;
            ApplyCharacterDraftToControls(id);
            int selectedIndex = -1;
            for (int index = 0; index < cboEquipWeapon.Items.Count; index++)
            {
                EquipmentChoice choice =
                    cboEquipWeapon.Items[index] as EquipmentChoice;
                if (choice != null &&
                    !choice.IsOriginalPlaceholder &&
                    choice.Id == weaponId)
                {
                    selectedIndex = index;
                    break;
                }
            }
            if (selectedIndex >= 0)
                cboEquipWeapon.SelectedIndex = selectedIndex;
            updatingControls = false;
            ApplySelectedWeaponChoice();
        }

        internal void SelectArmorForTest(R3CharacterId id, int armorId)
        {
            if (loadedValues == null)
                return;
            CaptureDisplayedCharacterDraft();
            updatingControls = true;
            displayedCharacterId = id;
            ApplyCharacterDraftToControls(id);
            int selectedIndex = -1;
            for (int index = 0; index < cboEquipArmor.Items.Count; index++)
            {
                EquipmentChoice choice =
                    cboEquipArmor.Items[index] as EquipmentChoice;
                if (choice != null &&
                    !choice.IsOriginalPlaceholder &&
                    choice.Id == armorId)
                {
                    selectedIndex = index;
                    break;
                }
            }
            if (selectedIndex >= 0)
                cboEquipArmor.SelectedIndex = selectedIndex;
            updatingControls = false;
            ApplySelectedArmorChoice();
        }

        internal int ApplyMaxEquipmentForTest(bool allCharacters)
        {
            return ApplyMaxEquipmentDrafts(allCharacters);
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

        internal int PendingWarningCountForTest()
        {
            try
            {
                List<R3FieldChange> changes = BuildEditorChanges();
                int count = 0;
                for (int index = 0; index < changes.Count; index++)
                {
                    if (changes[index].Warning.Length > 0)
                        count++;
                }
                return count;
            }
            catch
            {
                return -1;
            }
        }

        internal bool PendingRequiresStoryConfirmationForTest()
        {
            try
            {
                return ContainsStoryItemChange(BuildEditorChanges());
            }
            catch
            {
                return false;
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
