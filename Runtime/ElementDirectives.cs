using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace ElementPlus.UI
{
    /// <summary>Attaches reusable pointer, wheel and focus behavior to native Unity elements.</summary>
    public static class ElementDirectives
    {
        /// <summary>Reports panel pointer presses outside an element without taking ownership of the event.</summary>
        public static IDisposable ObserveOutsidePress(VisualElement scope, Action<Vector2> pressed, Predicate<VisualElement> exclude = null)
        {
            ArgumentNullException.ThrowIfNull(scope);
            ArgumentNullException.ThrowIfNull(pressed);
            return TrackRoot(scope, root => root.RegisterCallback<PointerDownEvent>(OnPress, TrickleDown.TrickleDown),
                root => root.UnregisterCallback<PointerDownEvent>(OnPress, TrickleDown.TrickleDown));

            void OnPress(PointerDownEvent change)
            {
                if (change.target is VisualElement target && target != scope && !scope.Contains(target) && exclude?.Invoke(target) != true)
                {
                    pressed(change.position);
                }
            }
        }

        /// <summary>Repeats an action while the primary pointer stays captured by the element.</summary>
        public static IDisposable RepeatPress(VisualElement target, Action action, long delayMilliseconds = 380, long intervalMilliseconds = 80)
        {
            ArgumentNullException.ThrowIfNull(target);
            ArgumentNullException.ThrowIfNull(action);
            ArgumentOutOfRangeException.ThrowIfNegative(delayMilliseconds);
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(intervalMilliseconds);
            int pointer = -1;
            IVisualElementScheduledItem schedule = null;
            target.RegisterCallback<PointerDownEvent>(OnPress);
            target.RegisterCallback<PointerUpEvent>(OnRelease);
            target.RegisterCallback<PointerCancelEvent>(OnCancel);
            target.RegisterCallback<PointerCaptureOutEvent>(OnCaptureOut);
            target.RegisterCallback<DetachFromPanelEvent>(OnDetach);
            return new Cleanup(() =>
            {
                Stop();
                target.UnregisterCallback<PointerDownEvent>(OnPress);
                target.UnregisterCallback<PointerUpEvent>(OnRelease);
                target.UnregisterCallback<PointerCancelEvent>(OnCancel);
                target.UnregisterCallback<PointerCaptureOutEvent>(OnCaptureOut);
                target.UnregisterCallback<DetachFromPanelEvent>(OnDetach);
            });

            void OnPress(PointerDownEvent change)
            {
                if (change.button != 0 || pointer >= 0 || !target.enabledInHierarchy)
                {
                    return;
                }

                pointer = change.pointerId;
                target.CapturePointer(pointer);
                schedule = target.schedule.Execute(Tick).StartingIn(delayMilliseconds).Every(intervalMilliseconds);
                InvokeAction();
            }

            void Tick()
            {
                if (pointer < 0 || !target.enabledInHierarchy || target.panel == null)
                {
                    Stop();
                    return;
                }

                InvokeAction();
            }

            void InvokeAction()
            {
                try
                {
                    action();
                }
                catch
                {
                    Stop();
                    throw;
                }
            }

            void OnRelease(PointerUpEvent change)
            {
                if (change.pointerId == pointer)
                {
                    Stop();
                }
            }

            void OnCancel(PointerCancelEvent change)
            {
                if (change.pointerId == pointer)
                {
                    Stop();
                }
            }

            void OnCaptureOut(PointerCaptureOutEvent change)
            {
                if (change.pointerId == pointer)
                {
                    Stop();
                }
            }

            void OnDetach(DetachFromPanelEvent change)
            {
                Stop();
            }

            void Stop()
            {
                schedule?.Pause();
                schedule = null;
                int previous = pointer;
                pointer = -1;
                if (previous >= 0 && target.HasPointerCapture(previous))
                {
                    target.ReleasePointer(previous);
                }
            }
        }

        /// <summary>Keeps Tab and Shift-Tab inside the element until the returned handle is disposed.</summary>
        public static IDisposable TrapFocus(VisualElement scope)
        {
            ArgumentNullException.ThrowIfNull(scope);
            scope.RegisterCallback<KeyDownEvent>(OnKey, TrickleDown.TrickleDown);
            return new Cleanup(() => scope.UnregisterCallback<KeyDownEvent>(OnKey, TrickleDown.TrickleDown));

            void OnKey(KeyDownEvent change)
            {
                if (change.keyCode != KeyCode.Tab)
                {
                    return;
                }

                var candidates = scope.Query<VisualElement>().ToList()
                    .Where(item => item.focusable && item.enabledInHierarchy && item.visible && item.tabIndex >= 0 &&
                        item.resolvedStyle.display != DisplayStyle.None && item.layout.width > 0 && item.layout.height > 0)
                    .OrderBy(item => item.tabIndex > 0 ? item.tabIndex : int.MaxValue).ToList();
                if (candidates.Count == 0)
                {
                    change.StopPropagation();
                    scope.focusController?.IgnoreEvent(change);
                    return;
                }

                int current = candidates.IndexOf(scope.focusController?.focusedElement as VisualElement);
                int next = current < 0 ? change.shiftKey ? candidates.Count - 1 : 0 :
                    (current + (change.shiftKey ? -1 : 1) + candidates.Count) % candidates.Count;
                candidates[next].Focus();
                change.StopPropagation();
                scope.focusController?.IgnoreEvent(change);
            }
        }

        /// <summary>Reports native scrolling delta and can consume the event when the callback handles it.</summary>
        public static IDisposable ObserveWheel(VisualElement element, Func<Vector3, bool> scroll)
        {
            ArgumentNullException.ThrowIfNull(element);
            ArgumentNullException.ThrowIfNull(scroll);
            element.RegisterCallback<WheelEvent>(OnWheel, TrickleDown.TrickleDown);
            return new Cleanup(() => element.UnregisterCallback<WheelEvent>(OnWheel, TrickleDown.TrickleDown));

            void OnWheel(WheelEvent change)
            {
                if (scroll(change.delta))
                {
                    change.StopPropagation();
                }
            }
        }

        private static IDisposable TrackRoot(VisualElement scope, Action<VisualElement> attach, Action<VisualElement> detach)
        {
            VisualElement root = null;
            scope.RegisterCallback<AttachToPanelEvent>(OnAttach);
            scope.RegisterCallback<DetachFromPanelEvent>(OnDetach);
            Connect(scope.panel?.visualTree);
            return new Cleanup(() =>
            {
                Connect(null);
                scope.UnregisterCallback<AttachToPanelEvent>(OnAttach);
                scope.UnregisterCallback<DetachFromPanelEvent>(OnDetach);
            });

            void OnAttach(AttachToPanelEvent change)
            {
                Connect(change.destinationPanel?.visualTree);
            }

            void OnDetach(DetachFromPanelEvent change)
            {
                Connect(null);
            }

            void Connect(VisualElement next)
            {
                if (root == next)
                {
                    return;
                }

                if (root != null)
                {
                    detach(root);
                }

                root = next;
                if (root != null)
                {
                    attach(root);
                }
            }
        }

        /// <summary>Releases a native callback registration once.</summary>
        private sealed class Cleanup : IDisposable
        {
            private Action _unsubscribe;

            internal Cleanup(Action unsubscribe)
            {
                _unsubscribe = unsubscribe;
            }

            public void Dispose()
            {
                var unsubscribe = _unsubscribe;
                _unsubscribe = null;
                unsubscribe?.Invoke();
            }
        }
    }
}
