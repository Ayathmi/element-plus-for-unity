using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine.UIElements;

namespace ElementPlus.UI
{
    /// <summary>Describes the number of appended records and whether another page is available.</summary>
    public readonly struct ElementInfinitePage
    {
        /// <summary>Gets the number of records appended by the loader.</summary>
        public int AppendedCount { get; }

        /// <summary>Gets whether subsequent requests can return more records.</summary>
        public bool HasMore { get; }

        /// <summary>Creates a result for one completed page.</summary>
        public ElementInfinitePage(int appendedCount, bool hasMore)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(appendedCount);
            AppendedCount = appendedCount;
            HasMore = hasMore;
        }
    }

    /// <summary>Loads another page near the bottom of a scroll view and coalesces concurrent requests.</summary>
    [UxmlElement]
    public partial class ElInfiniteScroll : ScrollView
    {
        private Func<CancellationToken, Task<ElementInfinitePage>> _loadPage;
        private CancellationTokenSource _activeRequest;
        private float _distance = 32;
        private bool _pending;
        private bool _failed;

        /// <summary>Reports an automatic loading failure. Call ResumeLoading after a retry decision.</summary>
        public event Action<Exception> LoadFailed;

        /// <summary>Gets or sets the request delegate. Append returned content on the Unity main thread.</summary>
        public Func<CancellationToken, Task<ElementInfinitePage>> LoadPage
        {
            get => _loadPage;
            set
            {
                _loadPage = value;
                QueueCheck();
            }
        }

        /// <summary>Gets whether a request is currently pending.</summary>
        public bool IsLoading => _activeRequest != null;

        /// <summary>Gets whether the loader can return another page.</summary>
        public bool HasMore { get; private set; } = true;

        /// <summary>Gets or sets the distance from the bottom, in panel pixels, that triggers a request.</summary>
        [UxmlAttribute]
        public float Distance
        {
            get => _distance;
            set
            {
                if (!float.IsFinite(value) || value < 0)
                {
                    throw new ArgumentOutOfRangeException(nameof(value));
                }

                _distance = value;
                QueueCheck();
            }
        }

        /// <summary>Gets or sets whether an empty or partially filled initial viewport should request a page.</summary>
        [UxmlAttribute]
        public bool Immediate { get; set; } = true;

        /// <summary>Creates a paginated vertical scroll view.</summary>
        public ElInfiniteScroll() : base(ScrollViewMode.Vertical)
        {
            AddToClassList("el-collection");
            verticalScroller.valueChanged += _ => QueueCheck();
            contentViewport.RegisterCallback<GeometryChangedEvent>(_ => QueueCheck());
            RegisterCallback<AttachToPanelEvent>(_ => QueueCheck());
            RegisterCallback<DetachFromPanelEvent>(_ => _activeRequest?.Cancel());
        }

        /// <summary>Requests a page directly and returns false when there is already a request or no remaining page.</summary>
        public async Task<bool> RequestMoreAsync()
        {
            if (_loadPage == null || IsLoading || !HasMore || !enabledInHierarchy)
            {
                return false;
            }

            using var lifetime = new CancellationTokenSource();
            _activeRequest = lifetime;
            ElementInfinitePage page;
            try
            {
                page = await _loadPage(lifetime.Token);
                lifetime.Token.ThrowIfCancellationRequested();
                HasMore = page.HasMore;
            }
            finally
            {
                _activeRequest = null;
            }

            if (page.AppendedCount > 0)
            {
                QueueCheck();
            }

            return true;
        }

        /// <summary>Resumes automatic requests after an error or after replacing the data source.</summary>
        public void ResumeLoading(bool hasMore = true)
        {
            _failed = false;
            HasMore = hasMore;
            QueueCheck();
        }

        private void QueueCheck()
        {
            if (_pending || panel == null)
            {
                return;
            }

            _pending = true;
            schedule.Execute(LoadWhenNearBottom);
        }

        private async void LoadWhenNearBottom()
        {
            _pending = false;
            if (_failed || panel == null || !HasMore || IsLoading || !enabledInHierarchy)
            {
                return;
            }

            var lastOffset = verticalScroller.highValue;
            if ((Immediate || lastOffset > 0) && lastOffset - verticalScroller.value <= _distance)
            {
                try
                {
                    await RequestMoreAsync();
                }
                catch (OperationCanceledException) when (panel == null)
                {
                }
                catch (Exception exception)
                {
                    _failed = true;
                    LoadFailed?.Invoke(exception);
                }
            }
        }
    }
}
