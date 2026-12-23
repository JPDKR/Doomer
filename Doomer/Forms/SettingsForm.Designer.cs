namespace Doomer.Forms
{
    partial class SettingsForm
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            grpGZDoom = new GroupBox();
            lblGZDoomExe = new Label();
            txtGZDoomLocation = new TextBox();
            btnBrowseExe = new Button();
            lblGZDoomPlugins = new Label();
            txtGZDoomPlugins = new TextBox();
            grpDSDADoom = new GroupBox();
            lblDSDADoomExe = new Label();
            txtDSDADoomLocation = new TextBox();
            btnBrowseDSDAExe = new Button();
            grpBatchs = new GroupBox();
            lblBatchsLocation = new Label();
            txtBatchsLocation = new TextBox();
            btnBrowseBatchs = new Button();
            lblBatchsExtension = new Label();
            txtBatchsExtension = new TextBox();
            grpImages = new GroupBox();
            lblImagesLocation = new Label();
            txtImagesLocation = new TextBox();
            btnBrowseImages = new Button();
            lblImagesExtension = new Label();
            txtImagesExtension = new TextBox();
            grpWads = new GroupBox();
            lblWadsLocation = new Label();
            txtWadsLocation = new TextBox();
            btnBrowseWads = new Button();
            grpIWads = new GroupBox();
            lblIWadDoom = new Label();
            txtIWadDoom = new TextBox();
            btnBrowseIWadDoom = new Button();
            lblIWadDoom2 = new Label();
            txtIWadDoom2 = new TextBox();
            btnBrowseIWadDoom2 = new Button();
            lblIWadTnt = new Label();
            txtIWadTnt = new TextBox();
            btnBrowseIWadTnt = new Button();
            lblIWadPlutonia = new Label();
            txtIWadPlutonia = new TextBox();
            btnBrowseIWadPlutonia = new Button();
            grpIcons = new GroupBox();
            lblIconsWidth = new Label();
            nudWidth = new NumericUpDown();
            lblIconsHeight = new Label();
            nudHeight = new NumericUpDown();
            lblIconsPadding = new Label();
            nudPadding = new NumericUpDown();
            btnResetIcons = new Button();
            chkKeepAspectRatio = new CheckBox();
            grpInterface = new GroupBox();
            lblLanguage = new Label();
            cmbLanguage = new ComboBox();
            btnCancel = new Button();
            btnSave = new Button();
            grpGZDoom.SuspendLayout();
            grpDSDADoom.SuspendLayout();
            grpBatchs.SuspendLayout();
            grpImages.SuspendLayout();
            grpWads.SuspendLayout();
            grpIWads.SuspendLayout();
            grpIcons.SuspendLayout();
            grpInterface.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)nudWidth).BeginInit();
            ((System.ComponentModel.ISupportInitialize)nudHeight).BeginInit();
            ((System.ComponentModel.ISupportInitialize)nudPadding).BeginInit();
            SuspendLayout();
            //
            // grpGZDoom
            //
            grpGZDoom.Controls.Add(lblGZDoomExe);
            grpGZDoom.Controls.Add(txtGZDoomLocation);
            grpGZDoom.Controls.Add(btnBrowseExe);
            grpGZDoom.Controls.Add(lblGZDoomPlugins);
            grpGZDoom.Controls.Add(txtGZDoomPlugins);
            grpGZDoom.Location = new Point(8, 8);
            grpGZDoom.Name = "grpGZDoom";
            grpGZDoom.Size = new Size(524, 100);
            grpGZDoom.TabIndex = 0;
            grpGZDoom.TabStop = false;
            grpGZDoom.Text = "GZDoom";
            //
            // lblGZDoomExe
            //
            lblGZDoomExe.AutoSize = false;
            lblGZDoomExe.Location = new Point(8, 22);
            lblGZDoomExe.Name = "lblGZDoomExe";
            lblGZDoomExe.Size = new Size(85, 27);
            lblGZDoomExe.Text = "Executable";
            lblGZDoomExe.TextAlign = ContentAlignment.MiddleRight;
            //
            // txtGZDoomLocation
            //
            txtGZDoomLocation.Location = new Point(98, 22);
            txtGZDoomLocation.Name = "txtGZDoomLocation";
            txtGZDoomLocation.Size = new Size(308, 27);
            txtGZDoomLocation.TabIndex = 0;
            //
            // btnBrowseExe
            //
            btnBrowseExe.Location = new Point(412, 22);
            btnBrowseExe.Name = "btnBrowseExe";
            btnBrowseExe.Size = new Size(90, 27);
            btnBrowseExe.TabIndex = 1;
            btnBrowseExe.Text = "Browse...";
            btnBrowseExe.Click += BtnBrowseExe_Click;
            //
            // lblGZDoomPlugins
            //
            lblGZDoomPlugins.AutoSize = false;
            lblGZDoomPlugins.Location = new Point(8, 58);
            lblGZDoomPlugins.Name = "lblGZDoomPlugins";
            lblGZDoomPlugins.Size = new Size(85, 27);
            lblGZDoomPlugins.Text = "Plugins Folder";
            lblGZDoomPlugins.TextAlign = ContentAlignment.MiddleRight;
            //
            // txtGZDoomPlugins
            //
            txtGZDoomPlugins.Location = new Point(98, 58);
            txtGZDoomPlugins.Name = "txtGZDoomPlugins";
            txtGZDoomPlugins.Size = new Size(308, 27);
            txtGZDoomPlugins.TabIndex = 2;
            //
            // grpDSDADoom
            //
            grpDSDADoom.Controls.Add(lblDSDADoomExe);
            grpDSDADoom.Controls.Add(txtDSDADoomLocation);
            grpDSDADoom.Controls.Add(btnBrowseDSDAExe);
            grpDSDADoom.Location = new Point(8, 116);
            grpDSDADoom.Name = "grpDSDADoom";
            grpDSDADoom.Size = new Size(524, 64);
            grpDSDADoom.TabIndex = 1;
            grpDSDADoom.TabStop = false;
            grpDSDADoom.Text = "DSDA Doom";
            //
            // lblDSDADoomExe
            //
            lblDSDADoomExe.AutoSize = false;
            lblDSDADoomExe.Location = new Point(8, 22);
            lblDSDADoomExe.Name = "lblDSDADoomExe";
            lblDSDADoomExe.Size = new Size(85, 27);
            lblDSDADoomExe.Text = "Executable";
            lblDSDADoomExe.TextAlign = ContentAlignment.MiddleRight;
            //
            // txtDSDADoomLocation
            //
            txtDSDADoomLocation.Location = new Point(98, 22);
            txtDSDADoomLocation.Name = "txtDSDADoomLocation";
            txtDSDADoomLocation.Size = new Size(308, 27);
            txtDSDADoomLocation.TabIndex = 0;
            //
            // btnBrowseDSDAExe
            //
            btnBrowseDSDAExe.Location = new Point(412, 22);
            btnBrowseDSDAExe.Name = "btnBrowseDSDAExe";
            btnBrowseDSDAExe.Size = new Size(90, 27);
            btnBrowseDSDAExe.TabIndex = 1;
            btnBrowseDSDAExe.Text = "Browse...";
            btnBrowseDSDAExe.Click += BtnBrowseDSDAExe_Click;
            //
            // grpBatchs
            //
            grpBatchs.Controls.Add(lblBatchsLocation);
            grpBatchs.Controls.Add(txtBatchsLocation);
            grpBatchs.Controls.Add(btnBrowseBatchs);
            grpBatchs.Controls.Add(lblBatchsExtension);
            grpBatchs.Controls.Add(txtBatchsExtension);
            grpBatchs.Location = new Point(8, 188);
            grpBatchs.Name = "grpBatchs";
            grpBatchs.Size = new Size(524, 100);
            grpBatchs.TabIndex = 2;
            grpBatchs.TabStop = false;
            grpBatchs.Text = "Batch Files";
            //
            // lblBatchsLocation
            //
            lblBatchsLocation.AutoSize = false;
            lblBatchsLocation.Location = new Point(8, 22);
            lblBatchsLocation.Name = "lblBatchsLocation";
            lblBatchsLocation.Size = new Size(85, 27);
            lblBatchsLocation.Text = "Directory";
            lblBatchsLocation.TextAlign = ContentAlignment.MiddleRight;
            //
            // txtBatchsLocation
            //
            txtBatchsLocation.Location = new Point(98, 22);
            txtBatchsLocation.Name = "txtBatchsLocation";
            txtBatchsLocation.Size = new Size(308, 27);
            txtBatchsLocation.TabIndex = 3;
            //
            // btnBrowseBatchs
            //
            btnBrowseBatchs.Location = new Point(412, 22);
            btnBrowseBatchs.Name = "btnBrowseBatchs";
            btnBrowseBatchs.Size = new Size(90, 27);
            btnBrowseBatchs.TabIndex = 4;
            btnBrowseBatchs.Text = "Browse...";
            btnBrowseBatchs.Click += BtnBrowseBatchs_Click;
            //
            // lblBatchsExtension
            //
            lblBatchsExtension.AutoSize = false;
            lblBatchsExtension.Location = new Point(8, 58);
            lblBatchsExtension.Name = "lblBatchsExtension";
            lblBatchsExtension.Size = new Size(85, 27);
            lblBatchsExtension.Text = "Extension";
            lblBatchsExtension.TextAlign = ContentAlignment.MiddleRight;
            //
            // txtBatchsExtension
            //
            txtBatchsExtension.Location = new Point(98, 58);
            txtBatchsExtension.Name = "txtBatchsExtension";
            txtBatchsExtension.Size = new Size(100, 27);
            txtBatchsExtension.TabIndex = 5;
            //
            // grpImages
            //
            grpImages.Controls.Add(lblImagesLocation);
            grpImages.Controls.Add(txtImagesLocation);
            grpImages.Controls.Add(btnBrowseImages);
            grpImages.Controls.Add(lblImagesExtension);
            grpImages.Controls.Add(txtImagesExtension);
            grpImages.Location = new Point(8, 296);
            grpImages.Name = "grpImages";
            grpImages.Size = new Size(524, 100);
            grpImages.TabIndex = 3;
            grpImages.TabStop = false;
            grpImages.Text = "Images";
            //
            // lblImagesLocation
            //
            lblImagesLocation.AutoSize = false;
            lblImagesLocation.Location = new Point(8, 22);
            lblImagesLocation.Name = "lblImagesLocation";
            lblImagesLocation.Size = new Size(85, 27);
            lblImagesLocation.Text = "Directory";
            lblImagesLocation.TextAlign = ContentAlignment.MiddleRight;
            //
            // txtImagesLocation
            //
            txtImagesLocation.Location = new Point(98, 22);
            txtImagesLocation.Name = "txtImagesLocation";
            txtImagesLocation.Size = new Size(308, 27);
            txtImagesLocation.TabIndex = 6;
            //
            // btnBrowseImages
            //
            btnBrowseImages.Location = new Point(412, 22);
            btnBrowseImages.Name = "btnBrowseImages";
            btnBrowseImages.Size = new Size(90, 27);
            btnBrowseImages.TabIndex = 7;
            btnBrowseImages.Text = "Browse...";
            btnBrowseImages.Click += BtnBrowseImages_Click;
            //
            // lblImagesExtension
            //
            lblImagesExtension.AutoSize = false;
            lblImagesExtension.Location = new Point(8, 58);
            lblImagesExtension.Name = "lblImagesExtension";
            lblImagesExtension.Size = new Size(85, 27);
            lblImagesExtension.Text = "Extension";
            lblImagesExtension.TextAlign = ContentAlignment.MiddleRight;
            //
            // txtImagesExtension
            //
            txtImagesExtension.Location = new Point(98, 58);
            txtImagesExtension.Name = "txtImagesExtension";
            txtImagesExtension.Size = new Size(100, 27);
            txtImagesExtension.TabIndex = 8;
            //
            // grpWads
            //
            grpWads.Controls.Add(lblWadsLocation);
            grpWads.Controls.Add(txtWadsLocation);
            grpWads.Controls.Add(btnBrowseWads);
            grpWads.Location = new Point(540, 8);
            grpWads.Name = "grpWads";
            grpWads.Size = new Size(524, 64);
            grpWads.TabIndex = 4;
            grpWads.TabStop = false;
            grpWads.Text = "Wads";
            //
            // lblWadsLocation
            //
            lblWadsLocation.AutoSize = false;
            lblWadsLocation.Location = new Point(8, 22);
            lblWadsLocation.Name = "lblWadsLocation";
            lblWadsLocation.Size = new Size(85, 27);
            lblWadsLocation.Text = "Directory";
            lblWadsLocation.TextAlign = ContentAlignment.MiddleRight;
            //
            // txtWadsLocation
            //
            txtWadsLocation.Location = new Point(98, 22);
            txtWadsLocation.Name = "txtWadsLocation";
            txtWadsLocation.Size = new Size(308, 27);
            txtWadsLocation.TabIndex = 0;
            //
            // btnBrowseWads
            //
            btnBrowseWads.Location = new Point(412, 22);
            btnBrowseWads.Name = "btnBrowseWads";
            btnBrowseWads.Size = new Size(90, 27);
            btnBrowseWads.TabIndex = 1;
            btnBrowseWads.Text = "Browse...";
            btnBrowseWads.Click += BtnBrowseWads_Click;
            //
            // grpIWads
            //
            grpIWads.Controls.Add(lblIWadDoom);
            grpIWads.Controls.Add(txtIWadDoom);
            grpIWads.Controls.Add(btnBrowseIWadDoom);
            grpIWads.Controls.Add(lblIWadDoom2);
            grpIWads.Controls.Add(txtIWadDoom2);
            grpIWads.Controls.Add(btnBrowseIWadDoom2);
            grpIWads.Controls.Add(lblIWadTnt);
            grpIWads.Controls.Add(txtIWadTnt);
            grpIWads.Controls.Add(btnBrowseIWadTnt);
            grpIWads.Controls.Add(lblIWadPlutonia);
            grpIWads.Controls.Add(txtIWadPlutonia);
            grpIWads.Controls.Add(btnBrowseIWadPlutonia);
            grpIWads.Location = new Point(540, 80);
            grpIWads.Name = "grpIWads";
            grpIWads.Size = new Size(524, 160);
            grpIWads.TabIndex = 5;
            grpIWads.TabStop = false;
            grpIWads.Text = "IWADs";
            //
            // lblIWadDoom
            //
            lblIWadDoom.AutoSize = false;
            lblIWadDoom.Location = new Point(8, 22);
            lblIWadDoom.Name = "lblIWadDoom";
            lblIWadDoom.Size = new Size(160, 27);
            lblIWadDoom.Text = "DOOM";
            lblIWadDoom.TextAlign = ContentAlignment.MiddleRight;
            //
            // txtIWadDoom
            //
            txtIWadDoom.Location = new Point(172, 22);
            txtIWadDoom.Name = "txtIWadDoom";
            txtIWadDoom.Size = new Size(234, 27);
            txtIWadDoom.TabIndex = 0;
            //
            // btnBrowseIWadDoom
            //
            btnBrowseIWadDoom.Location = new Point(412, 22);
            btnBrowseIWadDoom.Name = "btnBrowseIWadDoom";
            btnBrowseIWadDoom.Size = new Size(90, 27);
            btnBrowseIWadDoom.TabIndex = 1;
            btnBrowseIWadDoom.Text = "Browse...";
            btnBrowseIWadDoom.Click += BtnBrowseIWad_Click;
            //
            // lblIWadDoom2
            //
            lblIWadDoom2.AutoSize = false;
            lblIWadDoom2.Location = new Point(8, 56);
            lblIWadDoom2.Name = "lblIWadDoom2";
            lblIWadDoom2.Size = new Size(160, 27);
            lblIWadDoom2.Text = "Doom II";
            lblIWadDoom2.TextAlign = ContentAlignment.MiddleRight;
            //
            // txtIWadDoom2
            //
            txtIWadDoom2.Location = new Point(172, 56);
            txtIWadDoom2.Name = "txtIWadDoom2";
            txtIWadDoom2.Size = new Size(234, 27);
            txtIWadDoom2.TabIndex = 2;
            //
            // btnBrowseIWadDoom2
            //
            btnBrowseIWadDoom2.Location = new Point(412, 56);
            btnBrowseIWadDoom2.Name = "btnBrowseIWadDoom2";
            btnBrowseIWadDoom2.Size = new Size(90, 27);
            btnBrowseIWadDoom2.TabIndex = 3;
            btnBrowseIWadDoom2.Text = "Browse...";
            btnBrowseIWadDoom2.Click += BtnBrowseIWad_Click;
            //
            // lblIWadTnt
            //
            lblIWadTnt.AutoSize = false;
            lblIWadTnt.Location = new Point(8, 90);
            lblIWadTnt.Name = "lblIWadTnt";
            lblIWadTnt.Size = new Size(160, 27);
            lblIWadTnt.Text = "TNT";
            lblIWadTnt.TextAlign = ContentAlignment.MiddleRight;
            //
            // txtIWadTnt
            //
            txtIWadTnt.Location = new Point(172, 90);
            txtIWadTnt.Name = "txtIWadTnt";
            txtIWadTnt.Size = new Size(234, 27);
            txtIWadTnt.TabIndex = 4;
            //
            // btnBrowseIWadTnt
            //
            btnBrowseIWadTnt.Location = new Point(412, 90);
            btnBrowseIWadTnt.Name = "btnBrowseIWadTnt";
            btnBrowseIWadTnt.Size = new Size(90, 27);
            btnBrowseIWadTnt.TabIndex = 5;
            btnBrowseIWadTnt.Text = "Browse...";
            btnBrowseIWadTnt.Click += BtnBrowseIWad_Click;
            //
            // lblIWadPlutonia
            //
            lblIWadPlutonia.AutoSize = false;
            lblIWadPlutonia.Location = new Point(8, 124);
            lblIWadPlutonia.Name = "lblIWadPlutonia";
            lblIWadPlutonia.Size = new Size(160, 27);
            lblIWadPlutonia.Text = "The Plutonia Experiment";
            lblIWadPlutonia.TextAlign = ContentAlignment.MiddleRight;
            //
            // txtIWadPlutonia
            //
            txtIWadPlutonia.Location = new Point(172, 124);
            txtIWadPlutonia.Name = "txtIWadPlutonia";
            txtIWadPlutonia.Size = new Size(234, 27);
            txtIWadPlutonia.TabIndex = 6;
            //
            // btnBrowseIWadPlutonia
            //
            btnBrowseIWadPlutonia.Location = new Point(412, 124);
            btnBrowseIWadPlutonia.Name = "btnBrowseIWadPlutonia";
            btnBrowseIWadPlutonia.Size = new Size(90, 27);
            btnBrowseIWadPlutonia.TabIndex = 7;
            btnBrowseIWadPlutonia.Text = "Browse...";
            btnBrowseIWadPlutonia.Click += BtnBrowseIWad_Click;
            //
            // grpIcons
            //
            grpIcons.Controls.Add(lblIconsWidth);
            grpIcons.Controls.Add(nudWidth);
            grpIcons.Controls.Add(lblIconsHeight);
            grpIcons.Controls.Add(nudHeight);
            grpIcons.Controls.Add(lblIconsPadding);
            grpIcons.Controls.Add(nudPadding);
            grpIcons.Controls.Add(btnResetIcons);
            grpIcons.Controls.Add(chkKeepAspectRatio);
            grpIcons.Location = new Point(540, 248);
            grpIcons.Name = "grpIcons";
            grpIcons.Size = new Size(524, 94);
            grpIcons.TabIndex = 6;
            grpIcons.TabStop = false;
            grpIcons.Text = "Icons";
            //
            // lblIconsWidth
            //
            lblIconsWidth.AutoSize = false;
            lblIconsWidth.Location = new Point(8, 24);
            lblIconsWidth.Name = "lblIconsWidth";
            lblIconsWidth.Size = new Size(48, 27);
            lblIconsWidth.Text = "Width";
            lblIconsWidth.TextAlign = ContentAlignment.MiddleRight;
            //
            // nudWidth
            //
            nudWidth.Location = new Point(60, 24);
            nudWidth.Maximum = new decimal(new int[] { 500, 0, 0, 0 });
            nudWidth.Minimum = new decimal(new int[] { 32, 0, 0, 0 });
            nudWidth.Name = "nudWidth";
            nudWidth.Size = new Size(70, 27);
            nudWidth.TabIndex = 9;
            nudWidth.Value = new decimal(new int[] { 120, 0, 0, 0 });
            nudWidth.TextChanged += NudWidth_TextChanged;
            //
            // lblIconsHeight
            //
            lblIconsHeight.AutoSize = false;
            lblIconsHeight.Location = new Point(152, 24);
            lblIconsHeight.Name = "lblIconsHeight";
            lblIconsHeight.Size = new Size(50, 27);
            lblIconsHeight.Text = "Height";
            lblIconsHeight.TextAlign = ContentAlignment.MiddleRight;
            //
            // nudHeight
            //
            nudHeight.Location = new Point(206, 24);
            nudHeight.Maximum = new decimal(new int[] { 500, 0, 0, 0 });
            nudHeight.Minimum = new decimal(new int[] { 32, 0, 0, 0 });
            nudHeight.Name = "nudHeight";
            nudHeight.Size = new Size(70, 27);
            nudHeight.TabIndex = 10;
            nudHeight.Value = new decimal(new int[] { 90, 0, 0, 0 });
            //
            // lblIconsPadding
            //
            lblIconsPadding.AutoSize = false;
            lblIconsPadding.Location = new Point(294, 24);
            lblIconsPadding.Name = "lblIconsPadding";
            lblIconsPadding.Size = new Size(55, 27);
            lblIconsPadding.Text = "Padding";
            lblIconsPadding.TextAlign = ContentAlignment.MiddleRight;
            //
            // nudPadding
            //
            nudPadding.Location = new Point(353, 24);
            nudPadding.Maximum = new decimal(new int[] { 50, 0, 0, 0 });
            nudPadding.Name = "nudPadding";
            nudPadding.Size = new Size(70, 27);
            nudPadding.TabIndex = 11;
            nudPadding.Value = new decimal(new int[] { 5, 0, 0, 0 });
            //
            // btnResetIcons
            //
            btnResetIcons.Location = new Point(432, 24);
            btnResetIcons.Name = "btnResetIcons";
            btnResetIcons.Size = new Size(84, 27);
            btnResetIcons.TabIndex = 12;
            btnResetIcons.Text = "Reset";
            btnResetIcons.Click += BtnResetIcons_Click;
            //
            // chkKeepAspectRatio
            //
            chkKeepAspectRatio.AutoSize = true;
            chkKeepAspectRatio.Location = new Point(60, 62);
            chkKeepAspectRatio.Name = "chkKeepAspectRatio";
            chkKeepAspectRatio.TabIndex = 13;
            chkKeepAspectRatio.Text = "Keep aspect ratio (the height follows the width)";
            chkKeepAspectRatio.CheckedChanged += ChkKeepAspectRatio_CheckedChanged;
            //
            // grpInterface
            //
            grpInterface.Controls.Add(lblLanguage);
            grpInterface.Controls.Add(cmbLanguage);
            grpInterface.Location = new Point(540, 350);
            grpInterface.Name = "grpInterface";
            grpInterface.Size = new Size(524, 64);
            grpInterface.TabIndex = 7;
            grpInterface.TabStop = false;
            grpInterface.Text = "Interface";
            //
            // lblLanguage
            //
            lblLanguage.AutoSize = false;
            lblLanguage.Location = new Point(8, 22);
            lblLanguage.Name = "lblLanguage";
            lblLanguage.Size = new Size(85, 27);
            lblLanguage.Text = "Language";
            lblLanguage.TextAlign = ContentAlignment.MiddleRight;
            //
            // cmbLanguage
            //
            cmbLanguage.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbLanguage.Location = new Point(98, 24);
            cmbLanguage.Name = "cmbLanguage";
            cmbLanguage.Size = new Size(200, 23);
            cmbLanguage.TabIndex = 0;
            //
            // btnCancel
            //
            btnCancel.Location = new Point(878, 440);
            btnCancel.Name = "btnCancel";
            btnCancel.Size = new Size(90, 30);
            btnCancel.TabIndex = 12;
            btnCancel.Text = "Cancel";
            btnCancel.Click += BtnCancel_Click;
            //
            // btnSave
            //
            btnSave.Location = new Point(974, 440);
            btnSave.Name = "btnSave";
            btnSave.Size = new Size(90, 30);
            btnSave.TabIndex = 13;
            btnSave.Text = "Save";
            btnSave.Click += BtnSave_Click;
            //
            // SettingsForm
            //
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(1072, 482);
            Controls.Add(grpGZDoom);
            Controls.Add(grpDSDADoom);
            Controls.Add(grpBatchs);
            Controls.Add(grpImages);
            Controls.Add(grpWads);
            Controls.Add(grpIWads);
            Controls.Add(grpIcons);
            Controls.Add(grpInterface);
            Controls.Add(btnCancel);
            Controls.Add(btnSave);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Name = "SettingsForm";
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            Text = "Settings";
            grpGZDoom.ResumeLayout(false);
            grpDSDADoom.ResumeLayout(false);
            grpBatchs.ResumeLayout(false);
            grpImages.ResumeLayout(false);
            grpWads.ResumeLayout(false);
            grpIWads.ResumeLayout(false);
            grpIcons.ResumeLayout(false);
            grpInterface.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)nudWidth).EndInit();
            ((System.ComponentModel.ISupportInitialize)nudHeight).EndInit();
            ((System.ComponentModel.ISupportInitialize)nudPadding).EndInit();
            ResumeLayout(false);
        }

        #endregion

        private GroupBox grpGZDoom;
        private Label lblGZDoomExe;
        private TextBox txtGZDoomLocation;
        private Button btnBrowseExe;
        private Label lblGZDoomPlugins;
        private TextBox txtGZDoomPlugins;
        private GroupBox grpDSDADoom;
        private Label lblDSDADoomExe;
        private TextBox txtDSDADoomLocation;
        private Button btnBrowseDSDAExe;
        private GroupBox grpBatchs;
        private Label lblBatchsLocation;
        private TextBox txtBatchsLocation;
        private Button btnBrowseBatchs;
        private Label lblBatchsExtension;
        private TextBox txtBatchsExtension;
        private GroupBox grpImages;
        private Label lblImagesLocation;
        private TextBox txtImagesLocation;
        private Button btnBrowseImages;
        private Label lblImagesExtension;
        private TextBox txtImagesExtension;
        private GroupBox grpWads;
        private Label lblWadsLocation;
        private TextBox txtWadsLocation;
        private Button btnBrowseWads;
        private GroupBox grpIWads;
        private Label lblIWadDoom;
        private TextBox txtIWadDoom;
        private Button btnBrowseIWadDoom;
        private Label lblIWadDoom2;
        private TextBox txtIWadDoom2;
        private Button btnBrowseIWadDoom2;
        private Label lblIWadTnt;
        private TextBox txtIWadTnt;
        private Button btnBrowseIWadTnt;
        private Label lblIWadPlutonia;
        private TextBox txtIWadPlutonia;
        private Button btnBrowseIWadPlutonia;
        private GroupBox grpIcons;
        private Label lblIconsWidth;
        private NumericUpDown nudWidth;
        private Label lblIconsHeight;
        private NumericUpDown nudHeight;
        private Label lblIconsPadding;
        private NumericUpDown nudPadding;
        private Button btnResetIcons;
        private CheckBox chkKeepAspectRatio;
        private GroupBox grpInterface;
        private Label lblLanguage;
        private ComboBox cmbLanguage;
        private Button btnCancel;
        private Button btnSave;
    }
}
