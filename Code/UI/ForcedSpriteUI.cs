// Fixed by Oleg Kuvalda for WorldBox 0.51.2+
using UnityEngine;
using UnityEngine.UI;

public class ForcedSpriteUI : MonoBehaviour
{
    public Sprite forcedSprite;
    private Image img;

    void Awake() => img = GetComponent<Image>();

    void LateUpdate()
    {
        if (img != null && forcedSprite != null && img.sprite != forcedSprite)
            img.sprite = forcedSprite;
    }
}
