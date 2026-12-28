/// How much the player and camera listen to the controls.
public enum InputMode
{
    On,
    /// The Inventory or Shop is open and the player chose to keep walking. The movement keys and dragging
    /// to look work. The arrow keys, scroll wheel and gamepad belong to the menu.
    BesideMenu,
    Off,
}
