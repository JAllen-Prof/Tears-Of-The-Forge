using UnityEngine.InputSystem;
using UnityEngine.UIElements;

/// Small behaviours that make every menu feel the same.
public static class UIMotion
{
    static readonly CustomStyleProperty<float> FlowSpeed = new("--flow");

    /// Shows an element with a short slide and fade, or hides it at once so input is never held up.
    public static void SetShown(VisualElement element, bool shown)
    {
        if (element.ClassListContains("hidden") != shown) return;
        element.EnableInClassList("hidden", !shown);
        element.EnableInClassList("opening", shown);
        if (shown) element.schedule.Execute(() => element.RemoveFromClassList("opening")).StartingIn(1);
    }

    /// Lets the tier texture of an element drift sideways. Its --flow is the speed, in pixels per second;
    /// the low tiers stand still. The texture is twice as wide as the element and repeats.
    public static void Flow(VisualElement element)
    {
        float speed = 0f;
        IVisualElementScheduledItem drift = element.schedule.Execute(() =>
        {
            float width = element.resolvedStyle.width;
            if (!(width > 0f)) return;
            float offset = UnityEngine.Mathf.Repeat(UnityEngine.Time.unscaledTime * speed, width * 2f);
            element.style.backgroundPositionX = new BackgroundPosition(BackgroundPositionKeyword.Left, -offset);
        }).Every(33);
        drift.Pause();
        element.RegisterCallback<CustomStyleResolvedEvent>(evt =>
        {
            if (!evt.customStyle.TryGetValue(FlowSpeed, out float value)) value = 0f;
            if (value == speed) return;
            speed = value;
            if (speed > 0f)
            {
                drift.Resume();
                return;
            }
            drift.Pause();
            element.style.backgroundPositionX = StyleKeyword.Null;
        });
    }

    /// Sets up a text field for menus. W, A, S and D also move through menus, which would leave
    /// the field in the middle of a word. Enter runs onSubmit.
    public static void PrepareTyping(VisualElement field, System.Action onSubmit)
    {
        field.RegisterCallback<NavigationMoveEvent>(evt =>
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (!keyboard.wKey.isPressed && !keyboard.aKey.isPressed && !keyboard.sKey.isPressed && !keyboard.dKey.isPressed) return;
            field.focusController.IgnoreEvent(evt);
            evt.StopPropagation();
        }, TrickleDown.TrickleDown);
        field.RegisterCallback<KeyDownEvent>(evt =>
        {
            if (evt.keyCode is UnityEngine.KeyCode.Return or UnityEngine.KeyCode.KeypadEnter) onSubmit();
        }, TrickleDown.TrickleDown);
    }

    /// Scrolls to an element focused by keyboard or gamepad. A mouse press never scrolls,
    /// because the element would slide away from under the cursor before the click finished.
    public static void ScrollToOnNavigate(ScrollView view, VisualElement element)
    {
        bool pressed = false;
        element.RegisterCallback<PointerDownEvent>(_ => pressed = true, TrickleDown.TrickleDown);
        element.RegisterCallback<PointerUpEvent>(_ => pressed = false, TrickleDown.TrickleDown);
        element.RegisterCallback<PointerLeaveEvent>(_ => pressed = false);
        element.RegisterCallback<FocusInEvent>(_ =>
        {
            if (!pressed) view.ScrollTo(element);
        });
    }
}
