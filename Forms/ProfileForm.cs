using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using _4RTools.Model;
using _4RTools.Utils;

namespace _4RTools.Forms
{
    public partial class ProfileForm : Form
    {
        private readonly Container container;
        private readonly ToolTip profileToolTip;
        private CheckBox cbAutoSwitch;
        private Label lblTargetProfile;
        private TextBox txtBoundCharacter;
        private Button btnExportProfile;
        private Button btnImportProfile;
        private Button btnBackupZip;
        private Button btnRestoreZip;
        private Button btnCheckConflicts;
        private Button btnCustomTowns;
        private Button btnInspectStatus;
        private Button btnUseActiveChar;
        private Button btnSaveBinding;
        private Button btnClearBinding;
        private bool isUpdatingBindingUi;

        public ProfileForm(Container container)
        {
            InitializeComponent();
            this.container = container;
            this.profileToolTip = FormUtils.CreateHelpToolTip(this.components);
            NormalizeDesignerControlsLayout();
            InitializeImportExportButtons();
            InitializeCharacterBindingPanel();
            InitializeBackupAndDiagnosticsBar();
            this.lbProfilesList.SelectedIndexChanged += lbProfilesList_SelectedIndexChanged;
            RefreshProfileList();
            RefreshCharacterBindingUi();
            RefreshTooltips();
        }

        private void NormalizeDesignerControlsLayout()
        {
            this.Size = new Size(708, 329);

            this.label1.Location = new Point(16, 10);
            this.txtProfileName.Location = new Point(16, 30);
            this.txtProfileName.Size = new Size(254, 23);

            this.btnSave.Location = new Point(278, 28);
            this.btnSave.Size = new Size(94, 27);

            this.lblProfilesList.Location = new Point(16, 60);
            this.lbProfilesList.Location = new Point(16, 80);
            this.lbProfilesList.Size = new Size(254, 176);

            this.btnRemoveProfile.Location = new Point(278, 80);
            this.btnRemoveProfile.Size = new Size(94, 27);

            this.btnEditProfile.Location = new Point(278, 113);
            this.btnEditProfile.Size = new Size(94, 27);

            this.btnCopy.Location = new Point(278, 146);
            this.btnCopy.Size = new Size(94, 27);
        }

        public void RefreshTooltips()
        {
            if (this.profileToolTip == null)
            {
                return;
            }

            this.profileToolTip.SetToolTip(this.txtProfileName, LocalizationManager.T("tooltip.profile_name"));
            this.profileToolTip.SetToolTip(this.btnSave, LocalizationManager.T("tooltip.profile_create"));
            this.profileToolTip.SetToolTip(this.btnEditProfile, LocalizationManager.T("tooltip.profile_rename"));
            this.profileToolTip.SetToolTip(this.btnCopy, LocalizationManager.T("tooltip.profile_copy"));
            this.profileToolTip.SetToolTip(this.btnRemoveProfile, LocalizationManager.T("tooltip.profile_delete"));
            if (this.btnExportProfile != null) this.profileToolTip.SetToolTip(this.btnExportProfile, LocalizationManager.T("tooltip.profile_export"));
            if (this.btnImportProfile != null) this.profileToolTip.SetToolTip(this.btnImportProfile, LocalizationManager.T("tooltip.profile_import"));
            if (this.btnBackupZip != null) this.profileToolTip.SetToolTip(this.btnBackupZip, LocalizationManager.T("tooltip.profile_backup"));
            if (this.btnRestoreZip != null) this.profileToolTip.SetToolTip(this.btnRestoreZip, LocalizationManager.T("tooltip.profile_restore"));
            if (this.btnCheckConflicts != null) this.profileToolTip.SetToolTip(this.btnCheckConflicts, LocalizationManager.T("tooltip.profile_conflicts"));
            if (this.btnCustomTowns != null) this.profileToolTip.SetToolTip(this.btnCustomTowns, LocalizationManager.T("tooltip.profile_custom_towns"));
            if (this.btnInspectStatus != null) this.profileToolTip.SetToolTip(this.btnInspectStatus, LocalizationManager.T("tooltip.profile_inspect_status"));
            if (this.cbAutoSwitch != null) this.profileToolTip.SetToolTip(this.cbAutoSwitch, LocalizationManager.T("tooltip.profile_autoswitch"));
            if (this.txtBoundCharacter != null) this.profileToolTip.SetToolTip(this.txtBoundCharacter, LocalizationManager.T("tooltip.profile_autoswitch"));
            if (this.btnUseActiveChar != null) this.profileToolTip.SetToolTip(this.btnUseActiveChar, LocalizationManager.T("tooltip.profile_use_char"));
            if (this.btnSaveBinding != null) this.profileToolTip.SetToolTip(this.btnSaveBinding, LocalizationManager.T("tooltip.profile_save_char"));
            if (this.btnClearBinding != null) this.profileToolTip.SetToolTip(this.btnClearBinding, LocalizationManager.T("tooltip.profile_clear_char"));
        }

        private void InitializeImportExportButtons()
        {
            this.btnExportProfile = new Button
            {
                Location = new Point(278, 179),
                Name = "btnExportProfile",
                Size = new Size(94, 27),
                Text = "Export",
                UseVisualStyleBackColor = true
            };
            this.btnExportProfile.Click += btnExport_Click;

            this.btnImportProfile = new Button
            {
                Location = new Point(278, 212),
                Name = "btnImportProfile",
                Size = new Size(94, 27),
                Text = "Import",
                UseVisualStyleBackColor = true
            };
            this.btnImportProfile.Click += btnImport_Click;

            this.Controls.Add(this.btnExportProfile);
            this.Controls.Add(this.btnImportProfile);
        }

        private void InitializeBackupAndDiagnosticsBar()
        {
            this.btnBackupZip = new Button
            {
                Location = new Point(16, 272),
                Name = "btnBackupZip",
                Size = new Size(124, 34),
                Text = "Backup All (.zip)",
                UseVisualStyleBackColor = true
            };
            this.btnBackupZip.Click += btnBackupZip_Click;

            this.btnRestoreZip = new Button
            {
                Location = new Point(148, 272),
                Name = "btnRestoreZip",
                Size = new Size(124, 34),
                Text = "Restore (.zip)",
                UseVisualStyleBackColor = true
            };
            this.btnRestoreZip.Click += btnRestoreZip_Click;

            this.btnCheckConflicts = new Button
            {
                Location = new Point(280, 272),
                Name = "btnCheckConflicts",
                Size = new Size(128, 34),
                Text = "Key Conflicts",
                UseVisualStyleBackColor = true
            };
            this.btnCheckConflicts.Click += btnCheckConflicts_Click;

            this.btnCustomTowns = new Button
            {
                Location = new Point(416, 272),
                Name = "btnCustomTowns",
                Size = new Size(134, 34),
                Text = "Custom Towns",
                UseVisualStyleBackColor = true
            };
            this.btnCustomTowns.Click += btnCustomTowns_Click;

            this.btnInspectStatus = new Button
            {
                Location = new Point(558, 272),
                Name = "btnInspectStatus",
                Size = new Size(136, 34),
                Text = "Inspect Status IDs",
                UseVisualStyleBackColor = true
            };
            this.btnInspectStatus.Click += btnInspectStatus_Click;

            this.Controls.Add(this.btnBackupZip);
            this.Controls.Add(this.btnRestoreZip);
            this.Controls.Add(this.btnCheckConflicts);
            this.Controls.Add(this.btnCustomTowns);
            this.Controls.Add(this.btnInspectStatus);
        }

        private void InitializeCharacterBindingPanel()
        {
            GroupBox gbAutoSwitch = new GroupBox
            {
                Location = new Point(384, 10),
                Name = "gbAutoSwitchCharacter",
                Size = new Size(310, 246),
                TabStop = false,
                Text = "Auto-Switch by Character"
            };

            this.cbAutoSwitch = new CheckBox
            {
                AutoSize = true,
                Location = new Point(14, 24),
                Name = "cbAutoSwitch",
                Text = "Enable Auto-Switch",
                UseVisualStyleBackColor = true,
                Tag = FormUtils.SKIP_RESET_TAG
            };
            this.cbAutoSwitch.CheckedChanged += cbAutoSwitch_CheckedChanged;

            this.lblTargetProfile = new Label
            {
                Location = new Point(14, 52),
                Name = "lblTargetProfile",
                Size = new Size(282, 20),
                Text = "Profile: Default"
            };

            Label lblBoundChar = new Label
            {
                AutoSize = true,
                Location = new Point(14, 76),
                Name = "lblBoundChar",
                Text = "Character Names (comma):"
            };

            this.txtBoundCharacter = new TextBox
            {
                Location = new Point(14, 96),
                Name = "txtBoundCharacter",
                Size = new Size(282, 23),
                Tag = FormUtils.SKIP_RESET_TAG
            };

            this.btnUseActiveChar = new Button
            {
                Location = new Point(14, 126),
                Name = "btnUseActiveChar",
                Size = new Size(282, 27),
                Text = "Use Active Character",
                UseVisualStyleBackColor = true
            };
            this.btnUseActiveChar.Click += btnUseActiveChar_Click;

            this.btnSaveBinding = new Button
            {
                Location = new Point(14, 160),
                Name = "btnSaveBinding",
                Size = new Size(136, 27),
                Text = "Save",
                UseVisualStyleBackColor = true
            };
            this.btnSaveBinding.Click += btnSaveBinding_Click;

            this.btnClearBinding = new Button
            {
                Location = new Point(160, 160),
                Name = "btnClearBinding",
                Size = new Size(136, 27),
                Text = "Clear",
                UseVisualStyleBackColor = true
            };
            this.btnClearBinding.Click += btnClearBinding_Click;

            Label lblBindingHint = new Label
            {
                Font = FontManager.Regular(8.5F),
                Location = new Point(14, 196),
                Name = "lblBindingHint",
                Size = new Size(282, 40),
                Text = "Auto-loads profile when any listed character is detected (while OFF)."
            };

            gbAutoSwitch.Controls.Add(this.cbAutoSwitch);
            gbAutoSwitch.Controls.Add(this.lblTargetProfile);
            gbAutoSwitch.Controls.Add(lblBoundChar);
            gbAutoSwitch.Controls.Add(this.txtBoundCharacter);
            gbAutoSwitch.Controls.Add(this.btnUseActiveChar);
            gbAutoSwitch.Controls.Add(this.btnSaveBinding);
            gbAutoSwitch.Controls.Add(this.btnClearBinding);
            gbAutoSwitch.Controls.Add(lblBindingHint);

            this.Controls.Add(gbAutoSwitch);
        }

        private string GetTargetProfileForBinding()
        {
            if (this.lbProfilesList.SelectedItem != null)
            {
                return this.lbProfilesList.SelectedItem.ToString();
            }

            Profile current = ProfileSingleton.GetCurrent();
            return current != null ? current.Name : "Default";
        }

        public void RefreshCharacterBindingUi()
        {
            if (this.txtBoundCharacter == null || this.lblTargetProfile == null || this.cbAutoSwitch == null)
            {
                return;
            }

            this.isUpdatingBindingUi = true;
            try
            {
                string targetProfile = GetTargetProfileForBinding();
                this.cbAutoSwitch.Checked = this.container != null && this.container.GetAutoSwitchByCharacter();
                this.lblTargetProfile.Text = LocalizationManager.T("label.profile_prefix", targetProfile);
                this.txtBoundCharacter.Text = ProfileSingleton.GetBoundCharacter(targetProfile);
            }
            finally
            {
                this.isUpdatingBindingUi = false;
            }
        }

        private void lbProfilesList_SelectedIndexChanged(object sender, EventArgs e)
        {
            RefreshCharacterBindingUi();
        }

        private void cbAutoSwitch_CheckedChanged(object sender, EventArgs e)
        {
            if (this.isUpdatingBindingUi || this.container == null)
            {
                return;
            }

            this.container.SetAutoSwitchByCharacter(this.cbAutoSwitch.Checked);
        }

        private void btnUseActiveChar_Click(object sender, EventArgs e)
        {
            Client client = ClientSingleton.GetClient();
            if (client == null || !client.IsProcessAlive() || !client.HasMemorySupport)
            {
                MessageBox.Show(
                    LocalizationManager.T("msg.select_client_first"),
                    LocalizationManager.T("title.active_char"),
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            string name = client.ReadCharacterName();
            if (string.IsNullOrWhiteSpace(name))
            {
                MessageBox.Show(
                    LocalizationManager.T("msg.char_not_detected"),
                    LocalizationManager.T("title.active_char"),
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            this.txtBoundCharacter.Text = ProfileSingleton.AppendBoundCharacter(this.txtBoundCharacter.Text, name);
        }

        private void btnSaveBinding_Click(object sender, EventArgs e)
        {
            string targetProfile = GetTargetProfileForBinding();
            try
            {
                string charName = ProfileSingleton.NormalizeBoundCharacters(this.txtBoundCharacter.Text);
                ProfileSingleton.SetBoundCharacter(targetProfile, charName);
                RefreshCharacterBindingUi();

                if (!string.IsNullOrEmpty(charName) && this.container != null)
                {
                    Client client = ClientSingleton.GetClient();
                    if (client != null && client.IsProcessAlive() && client.HasMemorySupport)
                    {
                        string activeChar = client.ReadCharacterName();
                        if (!string.IsNullOrWhiteSpace(activeChar))
                        {
                            this.container.TryAutoSwitchProfileForCharacter(activeChar.Trim());
                        }
                    }
                }

                string msg = string.IsNullOrEmpty(charName)
                    ? LocalizationManager.T("msg.binding_cleared", targetProfile)
                    : LocalizationManager.T("msg.binding_saved", targetProfile, charName);
                MessageBox.Show(msg, LocalizationManager.T("title.char_binding"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                Logger.Warn("ProfileForm", "Failed to save character binding", ex);
                MessageBox.Show(
                    LocalizationManager.T("msg.binding_save_error", ex.Message),
                    LocalizationManager.T("title.error"),
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void btnClearBinding_Click(object sender, EventArgs e)
        {
            this.txtBoundCharacter.Text = string.Empty;
            btnSaveBinding_Click(sender, e);
        }

        private void RefreshProfileList()
        {
            string selected = this.lbProfilesList.SelectedItem as string;
            this.lbProfilesList.Items.Clear();

            foreach (string profile in Profile.ListAll())
            {
                if (!string.Equals(profile, "Default", StringComparison.OrdinalIgnoreCase))
                {
                    this.lbProfilesList.Items.Add(profile);
                }
            }

            if (!string.IsNullOrEmpty(selected) && this.lbProfilesList.Items.Contains(selected))
            {
                this.lbProfilesList.SelectedItem = selected;
            }

            RefreshCharacterBindingUi();
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            string newProfileName = this.txtProfileName.Text;
            if (string.IsNullOrWhiteSpace(newProfileName))
            {
                return;
            }

            try
            {
                string validName = ProfileSingleton.ValidateProfileName(newProfileName);
                ProfileSingleton.Create(validName);
                RefreshProfileList();
                this.container.refreshProfileList(validName);
                this.txtProfileName.Text = string.Empty;
            }
            catch (Exception ex)
            {
                Logger.Warn("ProfileForm", "Failed to create profile", ex);
                MessageBox.Show(ex.Message, LocalizationManager.T("title.warning"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void btnRemoveProfile_Click(object sender, EventArgs e)
        {
            if (this.lbProfilesList.SelectedItem == null)
            {
                MessageBox.Show(LocalizationManager.T("msg.profile_select_delete"), LocalizationManager.T("title.warning"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string selectedProfile = this.lbProfilesList.SelectedItem.ToString();
            if (string.Equals(selectedProfile, "Default", StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show(LocalizationManager.T("msg.profile_cannot_delete_default"), LocalizationManager.T("title.warning"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            ProfileSingleton.Delete(selectedProfile);
            RefreshProfileList();
            this.container.OnProfileDeleted(selectedProfile);
        }

        private void btnEdit_Click(object sender, EventArgs e)
        {
            if (this.lbProfilesList.SelectedItem == null)
            {
                MessageBox.Show(LocalizationManager.T("msg.profile_select_rename"), LocalizationManager.T("title.warning"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string selectedProfile = this.lbProfilesList.SelectedItem.ToString();
            if (string.Equals(selectedProfile, "Default", StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show(LocalizationManager.T("msg.profile_cannot_rename_default"), LocalizationManager.T("title.warning"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using (EditProfileName editProfileName = new EditProfileName())
            {
                editProfileName.SetProfileName(selectedProfile);
                LocalizationManager.ApplyToControlTree(editProfileName);
                ThemeManager.ApplyCurrentTheme(editProfileName);
                if (editProfileName.ShowDialog() == DialogResult.OK)
                {
                    RefreshProfileList();
                    this.container.OnProfileRenamed(selectedProfile, editProfileName.NewProfileName);
                }
            }
        }

        private void btnCopy_Click(object sender, EventArgs e)
        {
            if (this.lbProfilesList.SelectedItem == null)
            {
                MessageBox.Show(LocalizationManager.T("msg.profile_select_copy"), LocalizationManager.T("title.warning"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string selectedProfile = this.lbProfilesList.SelectedItem.ToString();
            if (string.Equals(selectedProfile, "Default", StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show(LocalizationManager.T("msg.profile_cannot_copy_default"), LocalizationManager.T("title.warning"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                ProfileSingleton.Copy(selectedProfile);
                RefreshProfileList();
                this.container.refreshProfileList();
            }
            catch (Exception ex)
            {
                Logger.Warn("ProfileForm", "Failed to copy profile", ex);
                MessageBox.Show(ex.Message, LocalizationManager.T("title.warning"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void btnExport_Click(object sender, EventArgs e)
        {
            string targetProfile = this.lbProfilesList.SelectedItem != null
                ? this.lbProfilesList.SelectedItem.ToString()
                : ProfileSingleton.GetCurrent().Name;

            using (SaveFileDialog dialog = new SaveFileDialog())
            {
                dialog.Filter = LocalizationManager.T("filter.profile_json");
                dialog.FileName = targetProfile + ".json";
                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        ProfileSingleton.Export(targetProfile, dialog.FileName);
                        MessageBox.Show(
                            LocalizationManager.T("msg.export_success"),
                            LocalizationManager.T("title.export_profile"),
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Information);
                    }
                    catch (Exception ex)
                    {
                        Logger.Warn("ProfileForm", "Failed to export profile", ex);
                        MessageBox.Show(
                            LocalizationManager.T("msg.export_error", ex.Message),
                            LocalizationManager.T("title.error"),
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void btnImport_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Filter = LocalizationManager.T("filter.profile_json");
                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        string importedName = ProfileSingleton.Import(dialog.FileName);
                        RefreshProfileList();
                        this.container.refreshProfileList();
                        MessageBox.Show(
                            LocalizationManager.T("msg.import_success", importedName),
                            LocalizationManager.T("title.import_profile"),
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Information);
                    }
                    catch (Exception ex)
                    {
                        Logger.Warn("ProfileForm", "Failed to import profile", ex);
                        MessageBox.Show(
                            LocalizationManager.T("msg.import_error", ex.Message),
                            LocalizationManager.T("title.error"),
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void btnBackupZip_Click(object sender, EventArgs e)
        {
            using (SaveFileDialog dialog = new SaveFileDialog())
            {
                dialog.Filter = LocalizationManager.T("filter.backup_zip");
                dialog.FileName = "4RTools-Backup-" + DateTime.Now.ToString("yyyyMMdd-HHmm") + ".zip";
                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        int count = ProfileBackupManager.ExportBackupZip(dialog.FileName);
                        MessageBox.Show(
                            LocalizationManager.T("msg.backup_success", count),
                            LocalizationManager.T("title.backup_all"),
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Information);
                    }
                    catch (Exception ex)
                    {
                        Logger.Warn("ProfileForm", "Failed to export full backup", ex);
                        MessageBox.Show(
                            LocalizationManager.T("msg.backup_error", ex.Message),
                            LocalizationManager.T("title.error"),
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void btnRestoreZip_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Filter = LocalizationManager.T("filter.backup_zip");
                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    if (MessageBox.Show(
                            LocalizationManager.T("msg.restore_confirm"),
                            LocalizationManager.T("title.restore_backup"),
                            MessageBoxButtons.YesNo,
                            MessageBoxIcon.Question) != DialogResult.Yes)
                    {
                        return;
                    }

                    try
                    {
                        BackupRestoreResult result = ProfileBackupManager.ImportBackupZip(dialog.FileName);
                        RefreshProfileList();
                        this.container.refreshProfileList();
                        this.container.ReloadCurrentProfile();

                        if (result.ServersRestored)
                        {
                            this.container.NotifyServersRestored();
                        }
                        if (result.SettingsRestored)
                        {
                            this.container.ReloadAppSettings();
                        }

                        string yesLabel = LocalizationManager.T("title.yes");
                        string noLabel = LocalizationManager.T("title.no");
                        string summary = LocalizationManager.T(
                            "msg.restore_summary",
                            result.ProfilesRestored,
                            result.ServersRestored ? yesLabel : noLabel,
                            result.SettingsRestored ? yesLabel : noLabel);
                        MessageBox.Show(summary, LocalizationManager.T("title.restore_backup"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    catch (Exception ex)
                    {
                        Logger.Warn("ProfileForm", "Failed to restore backup", ex);
                        MessageBox.Show(
                            LocalizationManager.T("msg.restore_error", ex.Message),
                            LocalizationManager.T("title.error"),
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void btnCheckConflicts_Click(object sender, EventArgs e)
        {
            Profile current = ProfileSingleton.GetCurrent();
            List<KeybindConflict> conflicts = KeybindConflictDetector.DetectConflicts(current);
            string report = KeybindConflictDetector.FormatReport(current != null ? current.Name : "Default", conflicts);
            MessageBoxIcon icon = conflicts.Count > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information;
            MessageBox.Show(report, LocalizationManager.T("title.key_conflicts"), MessageBoxButtons.OK, icon);
        }

        private void btnCustomTowns_Click(object sender, EventArgs e)
        {
            List<string> workingList = this.container != null
                ? this.container.GetCustomTownMaps()
                : Client.GetCustomTownMaps();

            using (Form dlg = new Form())
            {
                dlg.AutoScaleMode = AutoScaleMode.None;
                dlg.Text = LocalizationManager.T("title.custom_towns");
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.ClientSize = new Size(444, 336);
                dlg.Font = FontManager.Regular(8.5F);

                Label lblIntro = new Label
                {
                    Location = new Point(14, 12),
                    Size = new Size(416, 36),
                    Text = LocalizationManager.T("msg.custom_towns_intro", Client.BuiltInTownCount)
                };

                TextBox txtMapInput = new TextBox
                {
                    Location = new Point(14, 54),
                    Size = new Size(214, 23),
                    Tag = FormUtils.SKIP_RESET_TAG
                };

                Button btnAddMap = new Button
                {
                    Cursor = Cursors.Hand,
                    Location = new Point(234, 52),
                    Size = new Size(82, 26),
                    Text = LocalizationManager.T("btn.add"),
                    UseVisualStyleBackColor = true
                };

                Button btnAddCurrentMap = new Button
                {
                    Cursor = Cursors.Hand,
                    Location = new Point(322, 52),
                    Size = new Size(108, 26),
                    Text = LocalizationManager.T("btn.use_current_map"),
                    UseVisualStyleBackColor = true
                };

                ListBox lbCustomTowns = new ListBox
                {
                    Location = new Point(14, 86),
                    Size = new Size(416, 174),
                    IntegralHeight = false
                };

                Label lblStatus = new Label
                {
                    Location = new Point(14, 266),
                    Size = new Size(416, 20),
                    Font = FontManager.Regular(8F),
                    Text = LocalizationManager.T("msg.custom_towns_count", workingList.Count)
                };

                Button btnRemoveMap = new Button
                {
                    Cursor = Cursors.Hand,
                    Location = new Point(14, 294),
                    Size = new Size(88, 27),
                    Text = LocalizationManager.T("btn.remove"),
                    UseVisualStyleBackColor = true
                };

                Button btnClearAll = new Button
                {
                    Cursor = Cursors.Hand,
                    Location = new Point(108, 294),
                    Size = new Size(88, 27),
                    Text = LocalizationManager.T("btn.clear"),
                    UseVisualStyleBackColor = true
                };

                Button btnCancel = new Button
                {
                    Cursor = Cursors.Hand,
                    DialogResult = DialogResult.Cancel,
                    Location = new Point(248, 294),
                    Size = new Size(88, 27),
                    Text = LocalizationManager.T("btn.cancel"),
                    UseVisualStyleBackColor = true
                };

                Button btnSaveTowns = new Button
                {
                    Cursor = Cursors.Hand,
                    Location = new Point(342, 294),
                    Size = new Size(88, 27),
                    Text = LocalizationManager.T("btn.save"),
                    UseVisualStyleBackColor = true
                };

                System.Action refreshList = delegate
                {
                    workingList = Client.NormalizeCustomTownMaps(workingList);
                    lbCustomTowns.BeginUpdate();
                    try
                    {
                        lbCustomTowns.Items.Clear();
                        for (int i = 0; i < workingList.Count; i++)
                        {
                            lbCustomTowns.Items.Add(workingList[i]);
                        }
                    }
                    finally
                    {
                        lbCustomTowns.EndUpdate();
                    }

                    lblStatus.Text = LocalizationManager.T("msg.custom_towns_count", workingList.Count);
                };

                System.Action<string> addMapsFromInput = delegate(string rawText)
                {
                    List<string> parsed = Client.ParseCustomTownMaps(rawText);
                    if (parsed.Count == 0)
                    {
                        lblStatus.Text = LocalizationManager.T("msg.custom_towns_invalid");
                        return;
                    }

                    int addedCount = 0;
                    int builtInCount = 0;
                    for (int i = 0; i < parsed.Count; i++)
                    {
                        string code = parsed[i];
                        if (Client.IsBuiltInTownMap(code))
                        {
                            builtInCount++;
                            continue;
                        }

                        if (!workingList.Contains(code))
                        {
                            workingList.Add(code);
                            addedCount++;
                        }
                    }

                    refreshList();
                    if (addedCount > 0)
                    {
                        txtMapInput.Text = string.Empty;
                    }
                    else if (builtInCount > 0)
                    {
                        lblStatus.Text = LocalizationManager.T("msg.custom_towns_already_builtin", parsed[0]);
                    }
                    else
                    {
                        lblStatus.Text = LocalizationManager.T("msg.custom_towns_already_added", parsed[0]);
                    }
                };

                btnAddMap.Click += delegate
                {
                    addMapsFromInput(txtMapInput.Text);
                };

                txtMapInput.KeyDown += delegate(object s, KeyEventArgs ke)
                {
                    if (ke.KeyCode == Keys.Enter)
                    {
                        ke.SuppressKeyPress = true;
                        addMapsFromInput(txtMapInput.Text);
                    }
                };

                btnAddCurrentMap.Click += delegate
                {
                    Client activeClient = ClientSingleton.GetClient();
                    if (activeClient == null || !activeClient.IsProcessAlive() || !activeClient.HasMemorySupport)
                    {
                        lblStatus.Text = LocalizationManager.T("msg.select_client_first");
                        return;
                    }

                    string liveMap = Client.NormalizeMapName(activeClient.ReadCurrentMap());
                    if (string.IsNullOrEmpty(liveMap))
                    {
                        lblStatus.Text = LocalizationManager.T("aureum.current_map_unavailable");
                        return;
                    }

                    addMapsFromInput(liveMap);
                };

                btnRemoveMap.Click += delegate
                {
                    if (lbCustomTowns.SelectedItem == null)
                    {
                        return;
                    }

                    string selected = lbCustomTowns.SelectedItem.ToString();
                    workingList.RemoveAll(m => string.Equals(m, selected, StringComparison.OrdinalIgnoreCase));
                    refreshList();
                };

                btnClearAll.Click += delegate
                {
                    workingList.Clear();
                    refreshList();
                };

                btnSaveTowns.Click += delegate
                {
                    if (!string.IsNullOrWhiteSpace(txtMapInput.Text))
                    {
                        addMapsFromInput(txtMapInput.Text);
                    }

                    if (this.container != null)
                    {
                        this.container.SetCustomTownMaps(workingList);
                    }
                    else
                    {
                        Client.SetCustomTownMaps(workingList);
                    }

                    dlg.DialogResult = DialogResult.OK;
                    dlg.Close();
                };

                refreshList();

                dlg.Controls.Add(lblIntro);
                dlg.Controls.Add(txtMapInput);
                dlg.Controls.Add(btnAddMap);
                dlg.Controls.Add(btnAddCurrentMap);
                dlg.Controls.Add(lbCustomTowns);
                dlg.Controls.Add(lblStatus);
                dlg.Controls.Add(btnRemoveMap);
                dlg.Controls.Add(btnClearAll);
                dlg.Controls.Add(btnCancel);
                dlg.Controls.Add(btnSaveTowns);
                dlg.CancelButton = btnCancel;

                ThemeManager.ApplyTheme(dlg, ThemeManager.IsDarkMode);
                dlg.ShowDialog(this);
            }
        }

        private void btnInspectStatus_Click(object sender, EventArgs e)
        {
            Client activeClient = ClientSingleton.GetClient();
            if (activeClient == null || !activeClient.HasMemorySupport || !activeClient.IsProcessAlive())
            {
                MessageBox.Show(
                    LocalizationManager.T("msg.select_client_first"),
                    LocalizationManager.T("title.status_inspect"),
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            using (Form dlg = new Form())
            using (Font monoFont = new Font("Consolas", 9F, FontStyle.Regular))
            {
                dlg.Text = LocalizationManager.T("title.status_inspect");
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.ClientSize = new Size(440, 310);

                TextBox txtOutput = new TextBox
                {
                    Font = monoFont,
                    Location = new Point(12, 12),
                    Multiline = true,
                    ReadOnly = true,
                    ScrollBars = ScrollBars.Vertical,
                    Size = new Size(416, 250),
                    Text = activeClient.BuildActiveStatusReport()
                };

                Button btnRefreshStatus = new Button
                {
                    Location = new Point(12, 272),
                    Size = new Size(100, 26),
                    Text = LocalizationManager.IsPortuguese ? "Atualizar" : "Refresh",
                    UseVisualStyleBackColor = true
                };
                btnRefreshStatus.Click += delegate
                {
                    Client c = ClientSingleton.GetClient();
                    txtOutput.Text = c != null ? c.BuildActiveStatusReport() : LocalizationManager.T("msg.select_client_first");
                };

                Button btnCopyStatus = new Button
                {
                    Location = new Point(118, 272),
                    Size = new Size(100, 26),
                    Text = LocalizationManager.IsPortuguese ? "Copiar" : "Copy",
                    UseVisualStyleBackColor = true
                };
                btnCopyStatus.Click += delegate
                {
                    try
                    {
                        if (!string.IsNullOrEmpty(txtOutput.Text))
                        {
                            Clipboard.SetText(txtOutput.Text);
                        }
                    }
                    catch
                    {
                        // Ignore clipboard contention errors.
                    }
                };

                Button btnClose = new Button
                {
                    DialogResult = DialogResult.OK,
                    Location = new Point(328, 272),
                    Size = new Size(100, 26),
                    Text = LocalizationManager.IsPortuguese ? "Fechar" : "Close",
                    UseVisualStyleBackColor = true
                };

                dlg.Controls.Add(txtOutput);
                dlg.Controls.Add(btnRefreshStatus);
                dlg.Controls.Add(btnCopyStatus);
                dlg.Controls.Add(btnClose);
                dlg.AcceptButton = btnClose;
                ThemeManager.ApplyTheme(dlg, ThemeManager.IsDarkMode);
                dlg.ShowDialog(this);
            }
        }
    }
}
