using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace VRCore.Authentication.Editor
{
    /// <summary>
    /// Project Manager > User Management. Uses the same <see cref="JsonUserRepository"/> and
    /// <see cref="AuthenticationService"/> as the runtime, and only ever receives password-free user copies.
    /// </summary>
    public sealed class UserManagementEditorWindow : EditorWindow
    {
        private const string UxmlPath = "Assets/Authentication/Editor/UI/UserManagement.uxml";

        private enum Mode { View, Create, Edit, Reset }

        private JsonUserRepository m_repository;
        private AuthenticationService m_service;

        private readonly List<UserData> m_users = new List<UserData>();
        private readonly List<UserData> m_filtered = new List<UserData>();
        private string m_selectedId;
        private string m_search = string.Empty;
        private Mode m_mode = Mode.View;

        private ListView m_list;
        private Label m_banner, m_emptyLabel, m_formMessage, m_formTitle, m_storagePath;
        private Label m_statTotal, m_statActive, m_statDisabled, m_statAdmin;
        private Button m_btnEdit, m_btnReset, m_btnToggle, m_btnDelete;
        private VisualElement m_detailsView, m_detailsFields, m_editForm, m_identitySection, m_passwordSection;
        private Label m_detailsPlaceholder;
        private Label m_dId, m_dName, m_dUser, m_dRole, m_dStatus, m_dCreated, m_dLogin;
        private TextField m_fFullName, m_fUsername, m_fPassword, m_fConfirm;
        private EnumField m_fRole;
        private bool m_ready;

        [MenuItem("Project Manager/User Management")]
        public static void Open()
        {
            var window = GetWindow<UserManagementEditorWindow>();
            window.titleContent = new GUIContent("User Management");
            window.minSize = new Vector2(860, 500);
            window.Show();
        }

        private void CreateGUI()
        {
            var tree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(UxmlPath);
            if (tree == null)
            {
                rootVisualElement.Add(new Label("Missing UI file: " + UxmlPath));
                return;
            }

            m_repository = new JsonUserRepository();
            m_service = new AuthenticationService(m_repository, new PasswordHasher(), new AuthenticationValidator(), new SessionManager());

            var root = rootVisualElement;
            tree.CloneTree(root);

            m_banner = root.Q<Label>("banner");
            m_emptyLabel = root.Q<Label>("empty-label");
            m_storagePath = root.Q<Label>("storage-path");
            m_statTotal = root.Q<Label>("stat-total");
            m_statActive = root.Q<Label>("stat-active");
            m_statDisabled = root.Q<Label>("stat-disabled");
            m_statAdmin = root.Q<Label>("stat-admin");

            m_detailsView = root.Q("details-view");
            m_detailsFields = root.Q("details-fields");
            m_detailsPlaceholder = root.Q<Label>("details-placeholder");
            m_dId = root.Q<Label>("d-id");
            m_dName = root.Q<Label>("d-name");
            m_dUser = root.Q<Label>("d-user");
            m_dRole = root.Q<Label>("d-role");
            m_dStatus = root.Q<Label>("d-status");
            m_dCreated = root.Q<Label>("d-created");
            m_dLogin = root.Q<Label>("d-login");

            m_editForm = root.Q("edit-form");
            m_identitySection = root.Q("identity-section");
            m_passwordSection = root.Q("password-section");
            m_formTitle = root.Q<Label>("form-title");
            m_formMessage = root.Q<Label>("form-message");
            m_fFullName = root.Q<TextField>("f-fullname");
            m_fUsername = root.Q<TextField>("f-username");
            m_fPassword = root.Q<TextField>("f-password");
            m_fConfirm = root.Q<TextField>("f-confirm");
            m_fRole = root.Q<EnumField>("f-role");
            m_fRole.Init(UserRole.User);

            m_btnEdit = root.Q<Button>("btn-edit");
            m_btnReset = root.Q<Button>("btn-reset");
            m_btnToggle = root.Q<Button>("btn-toggle");
            m_btnDelete = root.Q<Button>("btn-delete");

            root.Q<Button>("btn-create").clicked += BeginCreate;
            m_btnEdit.clicked += BeginEdit;
            m_btnReset.clicked += BeginReset;
            m_btnToggle.clicked += ToggleStatus;
            m_btnDelete.clicked += DeleteSelected;
            root.Q<Button>("btn-refresh").clicked += () => { Reload(); ShowBanner("User list refreshed.", false); };
            root.Q<Button>("btn-save").clicked += Save;
            root.Q<Button>("btn-cancel").clicked += CancelForm;

            root.Q<ToolbarSearchField>("search").RegisterValueChangedCallback(evt =>
            {
                m_search = evt.newValue ?? string.Empty;
                ApplyFilter();
            });

            m_list = root.Q<ListView>("user-list");
            m_list.makeItem = MakeRow;
            m_list.bindItem = BindRow;
            m_list.fixedItemHeight = 28;
            m_list.selectionType = SelectionType.Single;
            m_list.showAlternatingRowBackgrounds = AlternatingRowBackground.ContentOnly;
            m_list.itemsSource = m_filtered;
            m_list.selectionChanged += OnSelectionChanged;

            m_storagePath.text = m_repository.FilePath;
            m_ready = true;
            Reload();
        }

        private void OnFocus()
        {
            if (m_ready && m_mode == Mode.View) Reload();
        }

        // -------------------------------------------------------------- data

        private void Reload()
        {
            var refresh = m_repository.Refresh();
            m_users.Clear();
            m_users.AddRange(m_service.GetUsers());
            m_users.Sort((a, b) => string.Compare(a.username, b.username, StringComparison.OrdinalIgnoreCase));

            if (!refresh.Success) ShowBanner(refresh.Message, true);
            else if (!string.IsNullOrEmpty(m_repository.LastWarning)) ShowBanner(m_repository.LastWarning, true);
            else HideBanner();

            ApplyFilter();
            UpdateStats();
        }

        private void ApplyFilter()
        {
            m_filtered.Clear();
            string q = m_search.Trim();
            foreach (var u in m_users)
            {
                if (q.Length == 0 ||
                    Contains(u.fullName, q) || Contains(u.username, q) || Contains(u.userId, q) ||
                    Contains(u.role.ToString(), q) || Contains(u.status.ToString(), q))
                    m_filtered.Add(u);
            }

            m_list.Rebuild();
            m_emptyLabel.style.display = m_filtered.Count == 0 ? DisplayStyle.Flex : DisplayStyle.None;

            int index = m_filtered.FindIndex(u => u.userId == m_selectedId);
            if (index >= 0) m_list.SetSelectionWithoutNotify(new[] { index });
            else
            {
                m_list.ClearSelection();
                m_selectedId = null;
            }
            RefreshSelectionUi();
        }

        private static bool Contains(string source, string value) =>
            source != null && source.IndexOf(value, StringComparison.OrdinalIgnoreCase) >= 0;

        private void UpdateStats()
        {
            int active = 0, disabled = 0, admins = 0;
            foreach (var u in m_users)
            {
                if (u.IsActive) active++; else disabled++;
                if (u.IsAdmin) admins++;
            }
            m_statTotal.text = m_users.Count.ToString();
            m_statActive.text = active.ToString();
            m_statDisabled.text = disabled.ToString();
            m_statAdmin.text = admins.ToString();
        }

        private UserData Selected => m_users.Find(u => u.userId == m_selectedId);

        // -------------------------------------------------------------- list

        private VisualElement MakeRow()
        {
            var row = new VisualElement();
            row.AddToClassList("um-row");

            row.Add(Cell("c-id", "um-cell--id"));
            row.Add(Cell("c-name", "um-cell--name"));
            row.Add(Cell("c-user", "um-cell--user"));
            row.Add(Cell("c-role", "um-cell--role"));
            row.Add(Cell("c-status", "um-cell--status"));
            row.Add(Cell("c-created", "um-cell--date"));
            row.Add(Cell("c-login", "um-cell--date"));

            var actions = new VisualElement();
            actions.AddToClassList("um-cell");
            actions.AddToClassList("um-cell--actions");
            actions.Add(RowButton("Edit", "a-edit", BeginEditFor));
            actions.Add(RowButton("Toggle", "a-toggle", ToggleStatusFor));
            actions.Add(RowButton("Delete", "a-delete", DeleteFor));
            row.Add(actions);
            return row;
        }

        private static Label Cell(string name, string cssClass)
        {
            var label = new Label { name = name };
            label.AddToClassList("um-cell");
            label.AddToClassList(cssClass);
            return label;
        }

        private static Button RowButton(string text, string name, Action<string> handler)
        {
            var button = new Button { text = text, name = name };
            button.AddToClassList("um-action");
            button.clicked += () =>
            {
                if (button.userData is string id) handler(id);
            };
            return button;
        }

        private void BindRow(VisualElement row, int index)
        {
            if (index < 0 || index >= m_filtered.Count) return;
            var u = m_filtered[index];

            var id = row.Q<Label>("c-id");
            id.text = u.userId.Length > 8 ? u.userId.Substring(0, 8) : u.userId;
            id.tooltip = u.userId;
            row.Q<Label>("c-name").text = u.fullName;
            row.Q<Label>("c-user").text = u.username;
            row.Q<Label>("c-role").text = u.role.ToString();

            var status = row.Q<Label>("c-status");
            status.text = u.status.ToString();
            status.EnableInClassList("um-status--active", u.IsActive);
            status.EnableInClassList("um-status--disabled", !u.IsActive);

            row.Q<Label>("c-created").text = FormatDate(u.CreatedUtc);
            row.Q<Label>("c-login").text = FormatDate(u.LastLoginUtc);

            row.Q<Button>("a-edit").userData = u.userId;
            var toggle = row.Q<Button>("a-toggle");
            toggle.userData = u.userId;
            toggle.text = u.IsActive ? "Disable" : "Enable";
            row.Q<Button>("a-delete").userData = u.userId;
        }

        private static string FormatDate(DateTime? utc) =>
            utc.HasValue ? utc.Value.ToLocalTime().ToString("yyyy-MM-dd HH:mm") : "Never";

        private void OnSelectionChanged(IEnumerable<object> items)
        {
            UserData picked = null;
            foreach (var item in items) { picked = item as UserData; break; }

            if (m_mode != Mode.View) CancelForm();
            m_selectedId = picked?.userId;
            RefreshSelectionUi();
        }

        private void SelectById(string id)
        {
            m_selectedId = id;
            int index = m_filtered.FindIndex(u => u.userId == id);
            if (index >= 0) m_list.SetSelectionWithoutNotify(new[] { index });
            RefreshSelectionUi();
        }

        private void RefreshSelectionUi()
        {
            var user = Selected;
            bool has = user != null;
            m_btnEdit.SetEnabled(has);
            m_btnReset.SetEnabled(has);
            m_btnToggle.SetEnabled(has);
            m_btnDelete.SetEnabled(has);
            m_btnToggle.text = has && !user.IsActive ? "Enable" : "Disable";

            m_detailsPlaceholder.style.display = has ? DisplayStyle.None : DisplayStyle.Flex;
            m_detailsFields.style.display = has ? DisplayStyle.Flex : DisplayStyle.None;
            if (has)
            {
                m_dId.text = "ID: " + user.userId;
                m_dName.text = "Full Name: " + user.fullName;
                m_dUser.text = "Username: " + user.username;
                m_dRole.text = "Role: " + user.role;
                m_dStatus.text = "Status: " + user.status;
                m_dCreated.text = "Created: " + FormatDate(user.CreatedUtc);
                m_dLogin.text = "Last Login: " + FormatDate(user.LastLoginUtc);
            }
        }

        // -------------------------------------------------------------- form

        private void ShowForm(Mode mode, string title)
        {
            m_mode = mode;
            m_formTitle.text = title;
            m_formMessage.text = string.Empty;
            m_detailsView.style.display = DisplayStyle.None;
            m_editForm.style.display = DisplayStyle.Flex;
            m_identitySection.style.display = mode == Mode.Reset ? DisplayStyle.None : DisplayStyle.Flex;
            m_passwordSection.style.display = mode == Mode.Create || mode == Mode.Reset ? DisplayStyle.Flex : DisplayStyle.None;
            m_fPassword.value = string.Empty;
            m_fConfirm.value = string.Empty;
        }

        private void CancelForm()
        {
            m_mode = Mode.View;
            m_fPassword.value = string.Empty;
            m_fConfirm.value = string.Empty;
            m_editForm.style.display = DisplayStyle.None;
            m_detailsView.style.display = DisplayStyle.Flex;
        }

        private void BeginCreate()
        {
            ShowForm(Mode.Create, "Create User");
            m_fFullName.value = string.Empty;
            m_fUsername.value = string.Empty;
            m_fRole.value = UserRole.User;
            m_fFullName.Focus();
        }

        private void BeginEditFor(string id)
        {
            SelectById(id);
            BeginEdit();
        }

        private void BeginEdit()
        {
            var user = Selected;
            if (user == null) return;
            ShowForm(Mode.Edit, "Edit User");
            m_fFullName.value = user.fullName;
            m_fUsername.value = user.username;
            m_fRole.value = user.role;
        }

        private void BeginReset()
        {
            var user = Selected;
            if (user == null) return;

            if (!EditorUtility.DisplayDialog("Reset Password",
                    $"Reset the password for '{user.username}'?\n\nTheir current password will stop working immediately.",
                    "Reset Password", "Cancel"))
                return;

            ShowForm(Mode.Reset, $"Reset Password: {user.username}");
        }

        private void Save()
        {
            AuthResult result;
            string successMessage;
            var user = Selected;

            switch (m_mode)
            {
                case Mode.Create:
                    if (!string.Equals(m_fPassword.value, m_fConfirm.value, StringComparison.Ordinal))
                    {
                        m_formMessage.text = "Passwords do not match.";
                        return;
                    }
                    result = m_service.CreateUser(m_fFullName.value, m_fUsername.value, m_fPassword.value, (UserRole)m_fRole.value, AccountStatus.Active);
                    successMessage = "User created.";
                    break;
                case Mode.Edit:
                    if (user == null) return;
                    result = m_service.UpdateUser(user.userId, m_fFullName.value, m_fUsername.value, (UserRole)m_fRole.value);
                    successMessage = "User updated.";
                    break;
                case Mode.Reset:
                    if (user == null) return;
                    result = m_service.ResetPassword(user.userId, m_fPassword.value, m_fConfirm.value);
                    successMessage = "Password reset.";
                    break;
                default:
                    return;
            }

            if (!result.Success)
            {
                m_formMessage.text = result.Message;
                return;
            }

            string createdId = result.User != null ? result.User.userId : null;
            CancelForm();
            Reload();
            if (createdId != null) SelectById(createdId);
            ShowBanner(successMessage, false);
        }

        // -------------------------------------------------------------- actions

        private void ToggleStatusFor(string id)
        {
            SelectById(id);
            ToggleStatus();
        }

        private void ToggleStatus()
        {
            var user = Selected;
            if (user == null) return;

            var result = m_service.SetStatus(user.userId, user.IsActive ? AccountStatus.Disabled : AccountStatus.Active);
            Reload();
            ShowBanner(result.Success ? (user.IsActive ? "User disabled." : "User enabled.") : result.Message, !result.Success);
        }

        private void DeleteFor(string id)
        {
            SelectById(id);
            DeleteSelected();
        }

        private void DeleteSelected()
        {
            var user = Selected;
            if (user == null) return;

            if (!EditorUtility.DisplayDialog("Delete User",
                    $"Permanently delete '{user.username}' ({user.fullName})?\n\nThis cannot be undone.",
                    "Delete", "Cancel"))
                return;

            var result = m_service.DeleteUser(user.userId);
            if (result.Success) m_selectedId = null;
            Reload();
            ShowBanner(result.Success ? "User deleted." : result.Message, !result.Success);
        }

        // -------------------------------------------------------------- banner

        private void ShowBanner(string message, bool isError)
        {
            m_banner.text = message;
            m_banner.EnableInClassList("um-banner--error", isError);
            m_banner.EnableInClassList("um-banner--ok", !isError);
        }

        private void HideBanner()
        {
            m_banner.text = string.Empty;
            m_banner.RemoveFromClassList("um-banner--error");
            m_banner.RemoveFromClassList("um-banner--ok");
        }
    }
}
