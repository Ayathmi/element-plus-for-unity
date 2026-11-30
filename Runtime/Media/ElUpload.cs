using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;

namespace ElementPlus.UI
{
    /// <summary>Records the current state of a queued file.</summary>
    public enum ElUploadStatus
    {
        Ready,
        Uploading,
        Succeeded,
        Failed,
        Canceled
    }

    /// <summary>Describes a file selected by the host and its explicitly provided content source.</summary>
    public sealed class ElUploadFile
    {
        /// <summary>Gets the display name provided by the picker.</summary>
        public string Name { get; }

        /// <summary>Gets the content length in bytes.</summary>
        public long Length { get; }

        /// <summary>Gets the MIME type supplied by the picker.</summary>
        public string ContentType { get; }

        /// <summary>Gets the factory for a new readable stream. The host upload handler owns that stream.</summary>
        public Func<Stream> OpenRead { get; }

        /// <summary>Creates a file descriptor without reading its contents.</summary>
        public ElUploadFile(string name, long length, string contentType, Func<Stream> openRead)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("A selected file requires a name.", nameof(name));
            }

            if (length < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(length));
            }

            Name = name;
            Length = length;
            ContentType = contentType;
            OpenRead = openRead ?? throw new ArgumentNullException(nameof(openRead));
        }
    }

    /// <summary>Represents an item in the upload queue.</summary>
    public sealed class ElUploadEntry
    {
        /// <summary>Gets the selected file descriptor.</summary>
        public ElUploadFile File { get; }

        /// <summary>Gets the current transfer status.</summary>
        public ElUploadStatus Status { get; internal set; }

        /// <summary>Gets the host-reported progress between zero and one.</summary>
        public float Progress { get; internal set; }

        /// <summary>Gets the last transfer error, if any.</summary>
        public string Error { get; internal set; }

        internal ElUploadEntry(ElUploadFile file)
        {
            File = file;
        }
    }

    /// <summary>Queues files from an application-supplied picker and transfers them through an explicit delegate.</summary>
    [UxmlElement]
    public partial class ElUpload : VisualElement
    {
        private readonly List<ElUploadEntry> _entries = new List<ElUploadEntry>();
        private readonly Dictionary<ElUploadEntry, UploadRow> _rows = new Dictionary<ElUploadEntry, UploadRow>();
        private readonly ElButton _select = new ElButton();
        private readonly ElButton _submit = new ElButton();
        private readonly ElButton _cancel = new ElButton();
        private readonly Label _status = new Label();
        private readonly VisualElement _list = new VisualElement();
        private CancellationTokenSource _picking;
        private CancellationTokenSource _uploading;
        private Func<CancellationToken, Task<IReadOnlyList<ElUploadFile>>> _filePicker;
        private Func<ElUploadFile, IProgress<float>, CancellationToken, Task> _uploadHandler;

        /// <summary>Raised when the selection cannot add a file to the queue.</summary>
        public event Action<ElUploadFile> FileRejected;

        /// <summary>Raised after the state or progress of a queued transfer changes.</summary>
        public event Action<ElUploadEntry> EntryChanged;

        /// <summary>Gets the current queued files.</summary>
        public ReadOnlyCollection<ElUploadEntry> Entries { get; }

        /// <summary>Gets or sets the host-provided file picker.</summary>
        public Func<CancellationToken, Task<IReadOnlyList<ElUploadFile>>> FilePicker
        {
            get => _filePicker;
            set
            {
                _filePicker = value;
                RefreshActions();
            }
        }

        /// <summary>Gets or sets the host-provided transfer operation.</summary>
        public Func<ElUploadFile, IProgress<float>, CancellationToken, Task> UploadHandler
        {
            get => _uploadHandler;
            set
            {
                _uploadHandler = value;
                RefreshActions();
            }
        }

        /// <summary>Gets or sets the optional extension and MIME filter, separated by commas.</summary>
        [UxmlAttribute]
        public string Accept { get; set; }

        /// <summary>Gets or sets whether more than one file can be queued.</summary>
        [UxmlAttribute]
        public bool Multiple { get; set; }

        /// <summary>Gets or sets the maximum queued file count. Zero has no additional limit.</summary>
        [UxmlAttribute]
        public int Limit { get; set; }

        /// <summary>Gets or sets the selection label.</summary>
        [UxmlAttribute]
        public string SelectText
        {
            get => _select.text;
            set => _select.text = value;
        }

        /// <summary>Gets or sets the upload label.</summary>
        [UxmlAttribute]
        public string UploadText
        {
            get => _submit.text;
            set => _submit.text = value;
        }

        /// <summary>Creates an empty queue with explicit select, upload and cancel actions.</summary>
        public ElUpload()
        {
            Entries = _entries.AsReadOnly();
            AddToClassList("el-upload");
            _list.AddToClassList("el-upload__list");
            _status.AddToClassList("el-upload__status");
            var actions = new VisualElement();
            actions.AddToClassList("el-upload__actions");
            SelectText = "Select files";
            UploadText = "Upload";
            _cancel.text = "Cancel";
            _select.Tone = ElementTone.Primary;
            _submit.Tone = ElementTone.Success;
            _select.clicked += OnPickClicked;
            _submit.clicked += OnUploadClicked;
            _cancel.clicked += CancelUpload;
            actions.Add(_select);
            actions.Add(_submit);
            actions.Add(_cancel);
            hierarchy.Add(actions);
            hierarchy.Add(_list);
            hierarchy.Add(_status);
            RefreshActions();
            RegisterCallback<DetachFromPanelEvent>(OnDetached);
        }

        /// <summary>Adds a host-selected file if it fits the configured filter and queue limits.</summary>
        public bool TryEnqueue(ElUploadFile file)
        {
            if (file == null)
            {
                throw new ArgumentNullException(nameof(file));
            }

            if ((!Multiple && _entries.Count > 0) || (Limit > 0 && _entries.Count >= Limit) || !IsAccepted(file))
            {
                FileRejected?.Invoke(file);
                return false;
            }

            var entry = new ElUploadEntry(file);
            var row = new UploadRow(entry, () => Remove(entry));
            _entries.Add(entry);
            _rows.Add(entry, row);
            _list.Add(row);
            RefreshActions();
            return true;
        }

        /// <summary>Removes a queued file that is not currently transferring.</summary>
        public bool Remove(ElUploadEntry entry)
        {
            if (entry == null || entry.Status == ElUploadStatus.Uploading || !_rows.Remove(entry, out UploadRow row))
            {
                return false;
            }

            _entries.Remove(entry);
            row.RemoveFromHierarchy();
            RefreshActions();
            return true;
        }

        /// <summary>Invokes the registered picker and queues the files it returns.</summary>
        public async Task<int> PickAsync(CancellationToken cancellationToken = default)
        {
            var picker = _filePicker ?? throw new InvalidOperationException("No file picker is configured.");
            if (_picking != null)
            {
                throw new InvalidOperationException("A file selection is already in progress.");
            }

            using var operation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            _picking = operation;
            RefreshActions();
            try
            {
                IReadOnlyList<ElUploadFile> selected = await picker(operation.Token);
                operation.Token.ThrowIfCancellationRequested();
                int added = 0;
                if (selected != null)
                {
                    foreach (ElUploadFile file in selected)
                    {
                        if (TryEnqueue(file))
                        {
                            added++;
                        }
                    }
                }

                return added;
            }
            finally
            {
                _picking = null;
                RefreshActions();
            }
        }

        /// <summary>Transfers queued and previously failed entries by invoking the registered host handler.</summary>
        public async Task SubmitAsync(CancellationToken cancellationToken = default)
        {
            var transfer = _uploadHandler ?? throw new InvalidOperationException("No upload handler is configured.");
            if (_uploading != null)
            {
                throw new InvalidOperationException("An upload is already in progress.");
            }

            using var operation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            _uploading = operation;
            RefreshActions();
            try
            {
                foreach (ElUploadEntry entry in _entries.ToArray())
                {
                    operation.Token.ThrowIfCancellationRequested();
                    if (_rows.ContainsKey(entry) && entry.Status != ElUploadStatus.Succeeded)
                    {
                        await Transfer(entry, transfer, operation.Token);
                    }
                }
            }
            finally
            {
                _uploading = null;
                RefreshActions();
            }
        }

        /// <summary>Requests cancellation of the current upload batch.</summary>
        public void CancelUpload() => _uploading?.Cancel();

        private async Task Transfer(ElUploadEntry entry,
            Func<ElUploadFile, IProgress<float>, CancellationToken, Task> handler, CancellationToken token)
        {
            entry.Status = ElUploadStatus.Uploading;
            entry.Error = null;
            entry.Progress = 0;
            RefreshEntry(entry);
            var progress = new Progress<float>(reported =>
            {
                if (entry.Status == ElUploadStatus.Uploading)
                {
                    entry.Progress = Mathf.Clamp01(reported);
                    RefreshEntry(entry);
                }
            });

            try
            {
                await handler(entry.File, progress, token);
                token.ThrowIfCancellationRequested();
                entry.Status = ElUploadStatus.Succeeded;
                entry.Progress = 1;
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                entry.Status = ElUploadStatus.Canceled;
                throw;
            }
            catch (Exception exception)
            {
                entry.Status = ElUploadStatus.Failed;
                entry.Error = exception.Message;
            }
            finally
            {
                RefreshEntry(entry);
            }
        }

        private bool IsAccepted(ElUploadFile file)
        {
            if (string.IsNullOrWhiteSpace(Accept))
            {
                return true;
            }

            foreach (string part in Accept.Split(','))
            {
                string value = part.Trim();
                if ((value.StartsWith(".", StringComparison.Ordinal) && file.Name.EndsWith(value, StringComparison.OrdinalIgnoreCase)) ||
                    (!string.IsNullOrEmpty(value) && string.Equals(file.ContentType, value, StringComparison.OrdinalIgnoreCase)) ||
                    (value.EndsWith("/*", StringComparison.Ordinal) && file.ContentType != null &&
                        file.ContentType.StartsWith(value.Substring(0, value.Length - 1), StringComparison.OrdinalIgnoreCase)))
                {
                    return true;
                }
            }

            return false;
        }

        private void RefreshActions()
        {
            _select.SetEnabled(_filePicker != null && _picking == null);
            _submit.SetEnabled(_uploadHandler != null && _uploading == null &&
                _entries.Exists(entry => entry.Status != ElUploadStatus.Succeeded));
            _cancel.SetEnabled(_uploading != null);
        }

        private void RefreshEntry(ElUploadEntry entry)
        {
            if (_rows.TryGetValue(entry, out UploadRow row))
            {
                row.Refresh(entry);
                EntryChanged?.Invoke(entry);
            }
        }

        private async void OnPickClicked()
        {
            try
            {
                int count = await PickAsync();
                _status.text = count == 0 ? "No files added" : string.Empty;
            }
            catch (OperationCanceledException)
            {
                _status.text = string.Empty;
            }
            catch (Exception exception)
            {
                _status.text = exception.Message;
            }
        }

        private async void OnUploadClicked()
        {
            try
            {
                _status.text = string.Empty;
                await SubmitAsync();
            }
            catch (OperationCanceledException)
            {
                _status.text = "Upload canceled";
            }
            catch (Exception exception)
            {
                _status.text = exception.Message;
            }
        }

        private void OnDetached(DetachFromPanelEvent change)
        {
            _picking?.Cancel();
            CancelUpload();
        }

        /// <summary>Displays a single transfer row with its status and removal action.</summary>
        private sealed class UploadRow : VisualElement
        {
            private readonly Label _state = new Label();
            private readonly ProgressBar _progress = new ProgressBar();
            private readonly ElButton _remove = new ElButton();

            public UploadRow(ElUploadEntry entry, Action remove)
            {
                AddToClassList("el-upload__row");
                var copy = new VisualElement();
                copy.AddToClassList("el-upload__copy");
                var name = new Label(entry.File.Name);
                name.AddToClassList("el-upload__name");
                _state.AddToClassList("el-upload__state");
                _progress.AddToClassList("el-upload__progress");
                _progress.lowValue = 0;
                _progress.highValue = 100;
                _remove.text = "Remove";
                _remove.Size = ElementSize.Small;
                _remove.Appearance = ElementButtonAppearance.Text;
                _remove.clicked += remove;
                copy.Add(name);
                copy.Add(_state);
                copy.Add(_progress);
                Add(copy);
                Add(_remove);
                Refresh(entry);
            }

            public void Refresh(ElUploadEntry entry)
            {
                _state.text = entry.Error ?? entry.Status.ToString();
                _progress.value = entry.Progress * 100f;
                _progress.style.display = entry.Status == ElUploadStatus.Uploading ? DisplayStyle.Flex : DisplayStyle.None;
                _remove.SetEnabled(entry.Status != ElUploadStatus.Uploading);
            }
        }
    }
}
