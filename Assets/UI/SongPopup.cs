using UnityEngine;
using UnityEngine.UIElements;

/// The small card in the bottom left corner that names a song when it starts, and fades away again.
public class SongPopup
{
    // Seconds, without the fade.
    const float ShowTime = 5f;

    readonly VisualElement card;
    readonly Label title;
    int announced;
    float left;

    public SongPopup(VisualElement card)
    {
        this.card = card;
        title = card.Q<Label>("title");
        announced = GameAudio.SongsStarted;
    }

    /// Call every frame. While it can't be shown, for example because a screen is open, it waits.
    public void Refresh(bool canShow)
    {
        if (announced != GameAudio.SongsStarted)
        {
            announced = GameAudio.SongsStarted;
            title.text = GameAudio.SongTitle;
            left = ShowTime;
        }
        if (GameSettings.MusicVolume.Value == 0) left = 0f;
        bool shown = canShow && left > 0f;
        if (shown) left -= Time.unscaledDeltaTime;
        card.EnableInClassList("song--away", !shown);
    }
}
