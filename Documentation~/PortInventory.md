# Element Plus port inventory

The source baseline is [Element Plus at commit `62ca6e51764f`](https://github.com/element-plus/element-plus/tree/62ca6e51764f49ed63a8db0a9584ab27773bf597). The module list comes from `packages/components/index.ts`. The installer lists come from `packages/element-plus/component.ts` and `packages/element-plus/plugin.ts`.

| Upstream module | Default installer entries | Implemented Unity functionality |
| --- | --- | --- |
| `affix` | `ElAffix` | Viewport-edge positioning inside a vertical ScrollView with top/bottom inset and state events. |
| `alert` | `ElAlert` | Title, description, semantic tone, dark fill, close action, and show again. |
| `autocomplete` | `ElAutocomplete` | Text filtering over a configurable option list with keyboard selection and a selection event. |
| `avatar` | `ElAvatar`, `ElAvatarGroup` | Image or text fallback, size and shape variants, and adjacent avatar groups. |
| `backtop` | `ElBacktop` | Threshold visibility and return to the top of a named or containing scroll view. |
| `badge` | `ElBadge` | Text, bounded counts, zero visibility, dot display, tone, and content. |
| `breadcrumb` | `ElBreadcrumb`, `ElBreadcrumbItem` | Linked segments, a configurable separator, terminal styling, and action callbacks. |
| `button` | `ElButton`, `ElButtonGroup` | Native keyboard/pointer actions, button appearance and size variants, and group layout. |
| `calendar` | `ElCalendar` | Inline month navigation and date selection using the date panel. |
| `card` | `ElCard` | Header, content slot, footer, and bordered styling. |
| `carousel` | `ElCarousel`, `ElCarouselItem` | Selectable slides with looping, configurable autoplay, direction, arrows, and indicators. |
| `cascader` | `ElCascader` | Hierarchical paths with separate column navigation and a compact dropdown trigger. |
| `cascader-panel` | `ElCascaderPanel` | Nested UXML or C# option trees, disabled nodes, columns, and optional branch selection. |
| `check-tag` | `ElCheckTag` | Native boolean toggle with semantic color and disabled state. |
| `checkbox` | `ElCheckbox`, `ElCheckboxButton`, `ElCheckboxGroup` | Native checkbox and button choice, mixed-state display, selectable values, and group limits. |
| `col` | `ElCol` | 24-unit column span and offset with row gutter support. |
| `collapse` | `ElCollapse`, `ElCollapseItem` | Accordion or multiple expanded items, guarded state changes, and content slots. |
| `collapse-transition` | `ElCollapseTransition` | Animated expansion and collapse of a measured content region. |
| `color-picker-panel` | `ElColorPickerPanel` | Interactive color channels, alpha, preset colors, and formatted color input. |
| `color-picker` | `ElColorPicker` | Popup color editor with parsed color text, selection and clear. |
| `config-provider` | `ElConfigProvider` | Scoped locale, compact text input density, and inherited disabled state. |
| `container` | `ElAside`, `ElContainer`, `ElFooter`, `ElHeader`, `ElMain` | Flex regions with horizontal/vertical composition, header/footer height, and sidebar width. |
| `countdown` | `ElCountdown` | UTC deadline, display formatting, cancellation, and one completion notification. |
| `date-picker` | `ElDatePicker` | Popup date selection, bounds, shortcuts, range workflow, and confirm/clear. |
| `date-picker-panel` | `ElDatePickerPanel` | Inline calendar with day/month/year/week and range modes, navigation, bounds and time endpoints. |
| `descriptions` | `ElDescriptions`, `ElDescriptionsItem` | Labeled fields with values or nested content, headings, and row layout. |
| `dialog` | `ElDialog` | Modal content with close reasons, dismissal guards, focus trap, and Escape. |
| `divider` | `ElDivider` | Horizontal and vertical separators with an optional caption. |
| `drawer` | `ElDrawer` | Modal drawer directions, constrained sizing, and dialog dismissal behavior. |
| `dropdown` | `ElDropdown`, `ElDropdownItem`, `ElDropdownMenu` | Trigger, optional hover, outside dismissal, grouped commands, and divider styling. |
| `empty` | `ElEmpty` | Description, optional illustration, and action slot. |
| `form` | `ElForm`, `ElFormItem` | Named field extraction, required and custom synchronous validation, error display, and submission. |
| `icon` | `ElIcon` | Text glyph or texture with rotation and USS sizing. |
| `image` | `ElImage` | Texture presentation, optional asynchronous loading provider, and preview. |
| `image-viewer` | `ElImageViewer` | Image sequences, zoom, rotation, navigation, and dialog dismissal. |
| `input` | `ElInput` | Native text editing with hint and clear action. |
| `input-number` | `ElInputNumber` | Bounded numbers, step controls, rounding precision, and value events. |
| `input-tag` | `ElInputTag` | Unique text tags with add, removal, capacity, Enter and Backspace. |
| `input-otp` | `ElInputOtp` | Fixed-length digit entry with paste handling, masking, focus navigation, and completion. |
| `link` | `ElLink` | Pointer and keyboard action, optional web URI, underline, and tone. |
| `menu` | `ElMenu`, `ElMenuItem`, `ElMenuItemGroup`, `ElSubMenu` | Active keys, grouped entries, expandable submenu, horizontal layout and selection events. |
| `overlay` | Public module outside the default installer | Panel-hosted backdrop and overlay content lifetime. |
| `page-header` | `ElPageHeader` | Back action, page title, and trailing content. |
| `pagination` | `ElPagination` | Page count, bounded current page, omission jumps, page size choices, and direct jump field. |
| `popconfirm` | `ElPopconfirm` | Anchored confirmation with accept and cancel events. |
| `popper` | `ElPopper` | Anchor placement, trigger modes, visible lifecycles, and configurable delays. |
| `progress` | `ElProgress` | Native progress bar, semantic tone, percentage label and clamped values. |
| `radio` | `ElRadio`, `ElRadioButton`, `ElRadioGroup` | Native radio choices and button styling with keyed single selection. |
| `rate` | `ElRate` | Integer rating, hover preview, clearable selection, and read-only display. |
| `result` | `ElResult` | Outcome title, description, tone, optional illustration, and actions. |
| `row` | `ElRow` | Wrapping 24-unit flex grid with gutter, distribution and alignment. |
| `scrollbar` | `ElScrollbar` | Native ScrollView with selectable scroll axes and styled thumbs. |
| `select` | `ElOption`, `ElOptionGroup`, `ElSelect` | Single or multiple selection, declarative groups, filtering, clear and keyboard actions. |
| `select-v2` | `ElSelectV2` | Native ListView recycling for the selector’s visible options. |
| `skeleton` | `ElSkeleton`, `ElSkeletonItem` | Loading state and reusable circle, text or rectangle placeholders. |
| `slider` | `ElSlider` | Native slider and stepped values constrained to the declared bounds. |
| `space` | `ElSpace` | Horizontal or vertical layout, wrap, and spacing presets. |
| `statistic` | `ElStatistic` | Numeric value, locale-aware formatting, heading, prefix, and suffix. |
| `steps` | `ElStep`, `ElSteps` | Horizontal or vertical progress and numbered active, completed, and upcoming steps. |
| `switch` | `ElSwitch` | Native binary state, track/knob appearance, and on/off text. |
| `table` | `ElTable`, `ElTableColumn` | Declarative columns, row data, native list presentation, sorting and selection. |
| `table-v2` | `ElAutoResizer`, `ElTableV2` | Virtualized native list rows and viewport-size observation. |
| `tabs` | `ElTabPane`, `ElTabs` | Keyed panes, horizontal/vertical tabs, arrow navigation, availability and close requests. |
| `tag` | `ElTag` | Size, semantic tones, dark/light/plain treatment, shape and close request. |
| `text` | `ElText` | Semantic text, size variants, wrap, and ellipsis. |
| `time-picker` | `ElTimePicker` | Single or range time inputs with endpoint validation, seconds and cancel/clear. |
| `time-select` | `ElTimeSelect` | Stepped time options with min/max constraints and native selection. |
| `timeline` | `ElTimeline`, `ElTimelineItem` | Chronological or reverse items with timestamp, marker, and content. |
| `tooltip` | `ElTooltip` | Anchored tooltip with trigger and delayed hide via popup services. |
| `transfer` | `ElTransfer` | Dual lists, filtering, selection, movement, and target order. |
| `tree` | `ElTree` | Node hierarchy with expansion, selection, checking and disabled propagation. |
| `tree-select` | `ElTreeSelect` | Searchable virtualized tree projection, leaf-only choice, and selected node access. |
| `tree-v2` | `ElTreeV2` | Virtualized display of expanded tree nodes. |
| `upload` | `ElUpload` | Provider-based file picking/transport, accepted types, limits, queue, progress and cancellation. |
| `virtual-list` | Public module outside the default installer | Fixed or variable-sized virtual lists and grids with visible-range recycling. |
| `watermark` | `ElWatermark` | Repeated decorative text or texture over content without intercepting input. |
| `tour` | `ElTour`, `ElTourStep` | Targeted steps, backdrop, navigation, placement and lifecycle events. |
| `anchor` | `ElAnchor`, `ElAnchorLink` | Named targets, nested links, scroll-to behavior, and active styling. |
| `segmented` | `ElSegmented` | Native single selection with configurable option captions. |
| `mention` | `ElMention` | Prefix-triggered suggestions and replacement of just the active mention token. |
| `splitter` | `ElSplitter`, `ElSplitterPanel` | Pointer grips between panels, two axes, and minimum/maximum pane constraints. |
| `infinite-scroll` | `ElInfiniteScroll` | Near-end detection and a guarded loading request for a scrolling list. |
| `loading` | `ElLoading` | Scoped/fullscreen masks, loading content, and a close guard. |
| `message` | `ElMessage` | Typed transient content, close action and configurable duration. |
| `message-box` | `ElMessageBox` | Async alert, confirmation and prompt results with optional input validation. |
| `notification` | `ElNotification` | Transient messages with configurable viewport positions. |
| `popover` | `ElPopover`, `ElPopoverDirective` | Anchored popup presentation with a disposable behavior attached to a native element. |

The baseline covers 87 public component modules, 111 default component entries, and 6 default plugin entries. The port contains a native type for each default installer entry and independent UXML templates for the visual entries. Overlay and four virtual viewport types represent the modules published outside the default installer.

`ElementDirectives` implements the four public directives as disposable C# behaviors for outside presses, press repetition, focus trapping, and wheel observation. `ElPopoverDirective` binds an anchored popup to a native element and disposes its subscriptions.

Native UI Toolkit coverage is described per module. Further parity work includes browser-specific mechanisms, less common props and slots, advanced table and form behavior, and visual comparison against the upstream examples across display sizes. In particular, the table and tree selector expose Unity-native selection patterns and the upload control relies on application-provided picking and transport.
