using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using R3Trainer.Rance3;

namespace R3Trainer.UI
{
    internal sealed class ChangePreviewDialog : Form
    {
        public ChangePreviewDialog(string savePath, IList<R3FieldChange> changes)
        {
            SuspendLayout();
            DpiLayout.PrepareForm(this);
            Text = "确认写入 — 改动预览";
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(650, 460);
            MinimumSize = new Size(560, 380);
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;
            Font = new Font("Microsoft YaHei UI", 9F);

            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.Padding = new Padding(12);
            root.ColumnCount = 1;
            root.RowCount = 3;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 72F));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));
            Controls.Add(root);

            Label info = new Label();
            info.Dock = DockStyle.Fill;
            info.Text = "将写入：" + System.IO.Path.GetFileName(savePath)
                + "\r\n共 " + changes.Count.ToString()
                + " 项改动。确认后自动生成 .bak 与历史快照，并通过临时文件和原子替换写入。";
            root.Controls.Add(info, 0, 0);

            ListView list = new ListView();
            list.Dock = DockStyle.Fill;
            list.View = View.Details;
            list.FullRowSelect = true;
            list.GridLines = true;
            list.HideSelection = false;
            list.MultiSelect = false;
            list.Columns.Add("项目", 250);
            list.Columns.Add("原值", 90);
            list.Columns.Add("新值", 90);
            list.Columns.Add("提示", 170);
            for (int index = 0; index < changes.Count; index++)
            {
                R3FieldChange change = changes[index];
                ListViewItem item = new ListViewItem(change.Name);
                item.SubItems.Add(change.OldValue.ToString());
                item.SubItems.Add(change.NewValue.ToString());
                item.SubItems.Add(String.IsNullOrEmpty(change.Warning) ? "—" : change.Warning);
                list.Items.Add(item);
            }
            root.Controls.Add(list, 0, 1);

            FlowLayoutPanel buttons = new FlowLayoutPanel();
            buttons.Dock = DockStyle.Fill;
            buttons.Margin = new Padding(0);
            buttons.FlowDirection = FlowDirection.RightToLeft;
            buttons.WrapContents = false;
            buttons.Padding = new Padding(0, 4, 0, 0);
            root.Controls.Add(buttons, 0, 2);

            Button ok = new Button();
            ok.Text = "写入存档";
            ok.Width = 104;
            ok.Height = 28;
            ok.DialogResult = DialogResult.OK;
            buttons.Controls.Add(ok);

            Button cancel = new Button();
            cancel.Text = "取消";
            cancel.Width = 84;
            cancel.Height = 28;
            cancel.DialogResult = DialogResult.Cancel;
            buttons.Controls.Add(cancel);

            AcceptButton = ok;
            CancelButton = cancel;
            ResumeLayout(false);
            PerformLayout();
            Load += delegate { DpiLayout.ApplyToForm(this); };
        }
    }
}

