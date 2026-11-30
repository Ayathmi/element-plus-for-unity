using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;

namespace ElementPlus.UI
{
    /// <summary>Displays a texture with loading and failure states and an optional image preview.</summary>
    [UxmlElement]
    public partial class ElImage : VisualElement
    {
        private readonly Image _image = new Image();
        private readonly Label _status = new Label();
        private CancellationTokenSource _request;
        private Texture2D _source;

        /// <summary>Raised when a texture becomes visible.</summary>
        public event Action<Texture2D> Loaded;

        /// <summary>Raised when the application-supplied image loader fails.</summary>
        public event Action<Exception> LoadFailed;

        /// <summary>Gets or sets the texture displayed in this view.</summary>
        [UxmlAttribute]
        public Texture2D Source
        {
            get => _source;
            set
            {
                CancelRequest();
                ApplyTexture(value);
            }
        }

        /// <summary>Gets or sets the native image fitting mode.</summary>
        [UxmlAttribute]
        public ScaleMode Fit
        {
            get => _image.scaleMode;
            set => _image.scaleMode = value;
        }

        /// <summary>Gets or sets text describing the image when it cannot be displayed.</summary>
        [UxmlAttribute]
        public string AlternativeText
        {
            get => tooltip;
            set
            {
                tooltip = value;
                if (_source == null && _request == null)
                {
                    ShowStatus(EmptyText());
                }
            }
        }

        /// <summary>Gets or sets whether pointer or keyboard activation opens a viewer.</summary>
        [UxmlAttribute]
        public bool PreviewEnabled
        {
            get => focusable;
            set
            {
                focusable = value;
                EnableInClassList("el-image--preview", value);
            }
        }

        /// <summary>Gets or sets an optional preview sequence. The displayed texture is used if empty.</summary>
        public IReadOnlyList<Texture2D> PreviewSources { get; set; }

        /// <summary>Creates an image surface with a usable placeholder.</summary>
        public ElImage()
        {
            AddToClassList("el-image");
            _image.AddToClassList("el-image__texture");
            _status.AddToClassList("el-image__status");
            _image.pickingMode = PickingMode.Ignore;
            _status.pickingMode = PickingMode.Ignore;
            Fit = ScaleMode.ScaleToFit;
            hierarchy.Add(_image);
            hierarchy.Add(_status);
            ApplyTexture(null);
            RegisterCallback<ClickEvent>(OnClick);
            RegisterCallback<NavigationSubmitEvent>(OnSubmit);
            RegisterCallback<DetachFromPanelEvent>(OnDetached);
        }

        /// <summary>Loads a texture through an explicit host provider and displays progress state.</summary>
        public async Task LoadAsync(Func<CancellationToken, Task<Texture2D>> provider,
            CancellationToken cancellationToken = default)
        {
            if (provider == null)
            {
                throw new ArgumentNullException(nameof(provider));
            }

            CancelRequest();
            using var request = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            _request = request;
            _source = null;
            _image.image = null;
            ShowStatus("Loading");

            try
            {
                Texture2D texture = await provider(request.Token);
                request.Token.ThrowIfCancellationRequested();
                if (texture == null)
                {
                    throw new InvalidOperationException("The image provider returned no texture.");
                }

                if (_request == request)
                {
                    ApplyTexture(texture);
                }
            }
            catch (OperationCanceledException) when (request.IsCancellationRequested)
            {
                if (_request == request)
                {
                    ShowStatus(EmptyText());
                }

                throw;
            }
            catch (Exception exception)
            {
                if (_request == request)
                {
                    ShowStatus("Image unavailable");
                    LoadFailed?.Invoke(exception);
                }

                throw;
            }
            finally
            {
                if (_request == request)
                {
                    _request = null;
                }
            }
        }

        /// <summary>Opens a texture preview above the current panel.</summary>
        public bool ShowPreview()
        {
            if (!PreviewEnabled || _source == null)
            {
                return false;
            }

            IReadOnlyList<Texture2D> sources = PreviewSources;
            if (sources == null || sources.Count == 0)
            {
                sources = new[] { _source };
            }

            int index = 0;
            for (int candidate = 0; candidate < sources.Count; candidate++)
            {
                if (sources[candidate] == _source)
                {
                    index = candidate;
                    break;
                }
            }

            var viewer = new ElImageViewer { Title = AlternativeText };
            viewer.SetImages(sources, index);
            return viewer.Show(this);
        }

        private string EmptyText() => string.IsNullOrWhiteSpace(AlternativeText) ? "No image" : AlternativeText;

        private void ApplyTexture(Texture2D texture)
        {
            _source = texture;
            _image.image = texture;
            ShowStatus(texture == null ? EmptyText() : null);
            if (texture != null)
            {
                Loaded?.Invoke(texture);
            }
        }

        private void ShowStatus(string text)
        {
            _status.text = text;
            _status.style.display = string.IsNullOrEmpty(text) ? DisplayStyle.None : DisplayStyle.Flex;
        }

        private void CancelRequest()
        {
            CancellationTokenSource request = _request;
            _request = null;
            request?.Cancel();
        }

        private void OnClick(ClickEvent change)
        {
            if (ShowPreview())
            {
                change.StopPropagation();
            }
        }

        private void OnDetached(DetachFromPanelEvent change)
        {
            if (_request != null)
            {
                CancelRequest();
                ShowStatus(EmptyText());
            }
        }

        private void OnSubmit(NavigationSubmitEvent change)
        {
            if (ShowPreview())
            {
                change.StopPropagation();
            }
        }
    }
}
