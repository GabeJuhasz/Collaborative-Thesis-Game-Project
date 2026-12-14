using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Scroll the credits until the player takes over. Esc uses the same action as Back.
[RequireComponent(typeof(ScrollRect))]
public class AutoScrollCredits : MonoBehaviour, IBeginDragHandler, IScrollHandler
{
    [Min(1f)] public float scrollTime = 20f;
    public Button backButton;

    ScrollRect scrollRect;
    float timer = -1.5f;
    bool manual;

    void Start()
    {
        scrollRect = GetComponent<ScrollRect>();
        scrollRect.verticalNormalizedPosition = 1f;
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape) && backButton != null)
        {
            backButton.onClick.Invoke();
            return;
        }

        if (manual || timer >= scrollTime) return;

        timer += Time.unscaledDeltaTime;
        scrollRect.verticalNormalizedPosition = Mathf.Lerp(1f, 0f, timer / scrollTime);
    }

    public void OnBeginDrag(PointerEventData eventData) => manual = true;
    public void OnScroll(PointerEventData eventData) => manual = true;
}
