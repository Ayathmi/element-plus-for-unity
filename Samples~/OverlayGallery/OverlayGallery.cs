using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;

namespace ElementPlus.UI.OverlaySamples
{
    /// <summary>Connects the overlay gallery asset to an attached UI Toolkit document.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class OverlayGallery : MonoBehaviour
    {
        [SerializeField] private VisualTreeAsset _layout = null;

        private VisualElement _gallery;
        private ElDialog _dialog;
        private ElDrawer _drawer;
        private ElMessageBox _messageBox;
        private ElPopoverDirective _attachment;
        private ElLoading _loading;
        private Texture2D[] _textures;

        private void OnEnable()
        {
            if (_layout == null)
            {
                return;
            }

            _gallery = _layout.CloneTree();
            _gallery.style.flexGrow = 1;
            GetComponent<UIDocument>().rootVisualElement.Add(_gallery);
            var result = _gallery.Q<Label>("result");
            result.text = "Choose a control to see its behavior.";
            _dialog = new ElDialog { Title = "Dialog", AlignCenter = true };
            _dialog.Add(new Label("Focus remains within this dialog until dismissal."));
            _drawer = new ElDrawer { Title = "Resizable drawer", Resizable = true };
            _drawer.Add(new Label("Drag the inside edge to resize the drawer."));
            _messageBox = new ElMessageBox { Title = "Confirm choice", Message = "Apply this selection?" };
            _loading = new ElLoading { Text = "Working" };

            var directiveAnchor = _gallery.Q<ElButton>("directive-anchor");
            _attachment = new ElPopoverDirective(directiveAnchor, new ElPopover { Text = "Attached to an existing button." });
            _gallery.Q<ElPopconfirm>("popconfirm").Confirmed += () => result.text = "Confirmed in the popover.";
            _gallery.Q<ElPopconfirm>("popconfirm").Canceled += () => result.text = "Canceled in the popover.";

            _gallery.Q<ElButton>("show-dialog").clicked += () => _dialog.Show(_gallery);
            _gallery.Q<ElButton>("show-drawer").clicked += () => _drawer.Show(_gallery);
            _gallery.Q<ElButton>("show-confirm").clicked += () => ShowMessageBox(result, ElMessageBoxMode.Confirm);
            _gallery.Q<ElButton>("show-prompt").clicked += () => ShowMessageBox(result, ElMessageBoxMode.Prompt);
            _gallery.Q<ElButton>("show-message").clicked += () =>
                new ElMessage { Message = "Changes saved.", Tone = ElementTone.Success, ShowClose = true }.Show(_gallery);
            _gallery.Q<ElButton>("show-notification").clicked += () =>
                new ElNotification { Title = "Work completed", Message = "This notice closes automatically." }.Show(_gallery);
            _gallery.Q<ElButton>("show-loading").clicked += ShowLoading;
            ConfigureMedia();
        }

        private void OnDisable()
        {
            if (_gallery == null)
            {
                return;
            }

            _attachment?.Dispose();
            _dialog.Open = false;
            _drawer.Open = false;
            _messageBox.Open = false;
            _loading.Close();
            _gallery.RemoveFromHierarchy();
            _gallery = null;
            foreach (Texture2D texture in _textures)
            {
                Destroy(texture);
            }
        }

        private async void ShowMessageBox(Label result, ElMessageBoxMode mode)
        {
            if (_messageBox.Open)
            {
                return;
            }

            _messageBox.Mode = mode;
            _messageBox.InputLabel = "Name";
            _messageBox.ValidateInput = input => string.IsNullOrWhiteSpace(input) ? "Enter a display name." : null;
            ElMessageBoxResult choice = await _messageBox.ShowAsync(_gallery);
            if (result.panel != null)
            {
                result.text = choice.Value == null ? choice.Reason.ToString() : $"{choice.Reason}: {choice.Value}";
            }
        }

        private void ShowLoading()
        {
            VisualElement target = _gallery.Q<VisualElement>("loading-target");
            if (_loading.parent == null && _loading.Show(target))
            {
                target.schedule.Execute(() => _loading.Close()).StartingIn(1200);
            }
        }

        private void ConfigureMedia()
        {
            _textures = new[]
            {
                MakeTexture(new Color(0.22f, 0.52f, 0.82f), new Color(0.64f, 0.82f, 0.96f)),
                MakeTexture(new Color(0.43f, 0.66f, 0.40f), new Color(0.78f, 0.89f, 0.70f))
            };
            var image = _gallery.Q<ElImage>("preview");
            image.Source = _textures[0];
            image.PreviewSources = _textures;
            var upload = _gallery.Q<ElUpload>("upload");
            var file = new ElUploadFile("example.txt", 3, "text/plain", () => new MemoryStream(new byte[] { 49, 50, 51 }));
            upload.FilePicker = _ => Task.FromResult<IReadOnlyList<ElUploadFile>>(new[] { file });
            upload.UploadHandler = async (selected, progress, cancellation) =>
            {
                using Stream input = selected.OpenRead();
                using var output = new MemoryStream();
                await input.CopyToAsync(output, 4096, cancellation);
                for (int part = 1; part <= 4; part++)
                {
                    await Task.Delay(120, cancellation);
                    progress.Report(part / 4f);
                }
            };
        }

        private static Texture2D MakeTexture(Color first, Color second)
        {
            const int size = 32;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int row = 0; row < size; row++)
            {
                for (int column = 0; column < size; column++)
                {
                    texture.SetPixel(column, row, Color.Lerp(first, second, (row + column) / (2f * size - 2f)));
                }
            }

            texture.Apply();
            return texture;
        }
    }
}
