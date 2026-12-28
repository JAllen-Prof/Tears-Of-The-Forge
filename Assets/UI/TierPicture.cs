using UnityEngine;
using UnityEngine.UIElements;

/// An item's picture in the design of its tier: a coloured frame around a dark backdrop.
/// The colours and textures come from the tier class (ItemText.TierClass) on this element or a parent.
[UxmlElement]
public partial class TierPicture : VisualElement
{
    readonly Image icon = new() { pickingMode = PickingMode.Ignore };

    public Texture Image { set => icon.image = value; }

    public TierPicture() : this(true) { }

    /// Leave flows off where many are shown at once.
    public TierPicture(bool flows)
    {
        pickingMode = PickingMode.Ignore;
        AddToClassList("tier-picture");
        AddToClassList("tier-fill");
        var back = new VisualElement { pickingMode = PickingMode.Ignore };
        back.AddToClassList("tier-picture__back");
        icon.AddToClassList("tier-picture__icon");
        back.Add(icon);
        Add(back);
        if (flows) UIMotion.Flow(this);
    }
}
