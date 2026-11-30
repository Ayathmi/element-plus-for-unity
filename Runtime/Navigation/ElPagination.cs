using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine.UIElements;

namespace ElementPlus.UI
{
    /// <summary>Generates page actions from an item count and page size.</summary>
    [UxmlElement]
    public partial class ElPagination : VisualElement
    {
        /// <summary>Raised when the current page changes.</summary>
        public event Action<int> PageChanged;

        /// <summary>Raised after the page size changes.</summary>
        public event Action<int> PageSizeChanged;

        private readonly Button _previous;
        private readonly Button _next;
        private readonly VisualElement _pages;
        private readonly IntegerField _jump;
        private readonly DropdownField _sizes;
        private int[] _pageSizes = Array.Empty<int>();
        private int _total;
        private int _pageSize = 10;
        private int _currentPage = 1;
        private int _pagerCount = 7;
        private bool _hideOnSinglePage;

        /// <summary>Gets the last page, with one page for an empty collection.</summary>
        public int PageCount => Math.Max(1, (int)(((long)_total + _pageSize - 1) / _pageSize));

        /// <summary>Gets or sets the number of available items.</summary>
        [UxmlAttribute]
        public int Total
        {
            get => _total;
            set
            {
                _total = Math.Max(0, value);
                SetCurrentPage(_currentPage);
            }
        }

        /// <summary>Gets or sets the number of items per page.</summary>
        [UxmlAttribute]
        public int PageSize
        {
            get => _pageSize;
            set
            {
                int newSize = Math.Max(1, value);

                if (newSize != _pageSize)
                {
                    _pageSize = newSize;
                    SetCurrentPage(_currentPage);
                    PageSizeChanged?.Invoke(_pageSize);
                }
            }
        }

        /// <summary>Gets or sets the selected page using one-based indexing.</summary>
        [UxmlAttribute]
        public int CurrentPage
        {
            get => _currentPage;
            set => SetCurrentPage(value);
        }

        /// <summary>Gets or sets the maximum number of page number and omission buttons.</summary>
        [UxmlAttribute]
        public int PagerCount
        {
            get => _pagerCount;
            set
            {
                _pagerCount = Math.Clamp(value, 5, 21);
                RefreshPager();
            }
        }

        /// <summary>Gets or sets comma-separated page sizes offered by the selector.</summary>
        [UxmlAttribute]
        public string PageSizeChoices
        {
            get => string.Join(",", _pageSizes);
            set
            {
                string[] tokens = (value ?? string.Empty).Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
                _pageSizes = tokens.Select(option => int.Parse(option, CultureInfo.InvariantCulture))
                    .Where(size => size > 0)
                    .Distinct()
                    .ToArray();
                RefreshSizes();
            }
        }

        /// <summary>Gets or sets whether the page number can be typed directly.</summary>
        [UxmlAttribute]
        public bool Jumper
        {
            get => _jump.style.display.value == DisplayStyle.Flex;
            set => _jump.style.display = value ? DisplayStyle.Flex : DisplayStyle.None;
        }

        /// <summary>Gets or sets whether to hide the pager when it represents a single page.</summary>
        [UxmlAttribute]
        public bool HideOnSinglePage
        {
            get => _hideOnSinglePage;
            set
            {
                _hideOnSinglePage = value;
                RefreshPager();
            }
        }

        /// <summary>Creates a pager with previous and next navigation.</summary>
        public ElPagination()
        {
            AddToClassList("el-pagination");
            _previous = new Button(Previous) { text = "‹", tooltip = "Previous page" };
            _previous.AddToClassList("el-pagination__button");
            _next = new Button(Next) { text = "›", tooltip = "Next page" };
            _next.AddToClassList("el-pagination__button");
            _pages = new VisualElement();
            _pages.AddToClassList("el-pagination__pages");
            _jump = new IntegerField { isDelayed = true, tooltip = "Go to page" };
            _jump.AddToClassList("el-pagination__jump");
            _jump.RegisterValueChangedCallback(change =>
            {
                change.StopPropagation();
                CurrentPage = change.newValue;
            });
            _sizes = new DropdownField { tooltip = "Items per page" };
            _sizes.RegisterValueChangedCallback(change =>
            {
                change.StopPropagation();
                PageSize = int.Parse(change.newValue, CultureInfo.InvariantCulture);
            });
            hierarchy.Add(_previous);
            hierarchy.Add(_pages);
            hierarchy.Add(_next);
            hierarchy.Add(_jump);
            hierarchy.Add(_sizes);
            Jumper = false;
            RefreshPager();
        }

        /// <summary>Selects the preceding page if available.</summary>
        public void Previous()
        {
            CurrentPage = _currentPage - 1;
        }

        /// <summary>Selects the next page if available.</summary>
        public void Next()
        {
            if (_currentPage < PageCount)
            {
                CurrentPage = _currentPage + 1;
            }
        }

        /// <summary>Clamps the page to the available list before reporting it.</summary>
        private void SetCurrentPage(int requested)
        {
            int previous = _currentPage;
            _currentPage = Math.Clamp(requested, 1, PageCount);
            RefreshPager();

            if (previous != _currentPage)
            {
                PageChanged?.Invoke(_currentPage);
            }
        }

        /// <summary>Rebuilds the page numbers and updates availability and the jump field.</summary>
        private void RefreshPager()
        {
            int last = PageCount;
            style.display = _hideOnSinglePage && last == 1 ? DisplayStyle.None : DisplayStyle.Flex;
            _previous.SetEnabled(_currentPage > 1);
            _next.SetEnabled(_currentPage < last);
            _jump.SetValueWithoutNotify(_currentPage);
            RefreshSizes();
            _pages.Clear();

            if (last <= _pagerCount)
            {
                AddPages(1, last);
                return;
            }

            int centerCount = _pagerCount - 4;
            long first = (long)_currentPage - centerCount / 2;
            long end = first + centerCount - 1;
            AddPage(1);

            if (first <= 2)
            {
                AddPages(2, _pagerCount - 2);
                AddOmission(_pagerCount - 1, last - 1);
            }
            else if (end >= last - 1)
            {
                int beforeWindow = last - _pagerCount + 2;
                AddOmission(2, beforeWindow);
                AddPages(beforeWindow + 1, last - 1);
            }
            else
            {
                AddOmission(2, (int)first - 1);
                AddPages((int)first, (int)end);
                AddOmission((int)end + 1, last - 1);
            }

            AddPage(last);
        }

        /// <summary>Displays an optional selector containing the configured and current page sizes.</summary>
        private void RefreshSizes()
        {
            _sizes.style.display = _pageSizes.Length == 0 ? DisplayStyle.None : DisplayStyle.Flex;
            _sizes.choices = _pageSizes.Append(_pageSize).Distinct().OrderBy(size => size)
                .Select(size => size.ToString(CultureInfo.InvariantCulture)).ToList();
            _sizes.SetValueWithoutNotify(_pageSize.ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>Adds a contiguous range of visible page number buttons.</summary>
        private void AddPages(int first, int last)
        {
            foreach (int page in Enumerable.Range(first, last - first + 1))
            {
                AddPage(page);
            }
        }

        /// <summary>Adds one page number button and marks it when selected.</summary>
        private void AddPage(int page)
        {
            string text = page.ToString(CultureInfo.InvariantCulture);
            var button = new Button(() => SelectAndFocus(page)) { text = text, name = "page-" + text };
            button.AddToClassList("el-pagination__button");
            button.EnableInClassList("el-pagination__button--active", page == _currentPage);
            _pages.Add(button);
        }

        /// <summary>Jumps into a group of page numbers omitted from the pager.</summary>
        private void AddOmission(int first, int last)
        {
            int middle = first + (last - first) / 2;
            var button = new Button(() => SelectAndFocus(middle)) { text = "…", tooltip = $"Pages {first} to {last}" };
            button.AddToClassList("el-pagination__button");
            _pages.Add(button);
        }

        /// <summary>Moves focus to the rebuilt page button after selecting a page.</summary>
        private void SelectAndFocus(int page)
        {
            CurrentPage = page;
            string current = _currentPage.ToString(CultureInfo.InvariantCulture);
            _pages.Q<Button>("page-" + current)?.Focus();
        }
    }
}
