using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public enum Suit { Hearts, Diamonds, Clubs, Spades }

public class CardItem : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public Suit suit;
    public int rank;
    public bool isFaceUp;

    public Image bg;
    public GameObject backPattern;
    public GameObject frontFrame;
    public Text topCornerText;
    public Text bottomCornerText;
    public Text centerText;

    [HideInInspector] public Transform parentAfterDrag;
    [HideInInspector] public ArrayList draggedStack = new ArrayList();
    private Canvas canvas;
    private CanvasGroup cg;
    private Shadow shadow;

    public bool IsRed => suit == Suit.Hearts || suit == Suit.Diamonds;

    public void Init(Suit s, int r, bool faceUp, Canvas c)
    {
        suit = s;
        rank = r;
        canvas = c;
        cg = (CanvasGroup)gameObject.AddComponent(typeof(CanvasGroup));
        shadow = (Shadow)gameObject.GetComponent(typeof(Shadow));
        SetFaceUp(faceUp);
    }

    public void SetFaceUp(bool faceUp)
    {
        isFaceUp = faceUp;
        if (bg != null) bg.raycastTarget = faceUp;
        if (isFaceUp)
        {
            bg.color = new Color(0.98f, 0.98f, 0.96f);
            if (backPattern != null) backPattern.SetActive(false);
            if (frontFrame != null) frontFrame.SetActive(true);

            string sStr = suit == Suit.Hearts ? "♥" : suit == Suit.Diamonds ? "♦" : suit == Suit.Clubs ? "♣" : "♠";
            string rStr = rank == 1 ? "A" : rank == 11 ? "J" : rank == 12 ? "Q" : rank == 13 ? "K" : rank.ToString();
            Color col = IsRed ? new Color(0.82f, 0.12f, 0.16f) : new Color(0.12f, 0.14f, 0.18f);

            string cornerStr = rStr + "\n" + sStr;
            topCornerText.text = cornerStr;
            topCornerText.color = col;

            bottomCornerText.text = cornerStr;
            bottomCornerText.color = col;

            centerText.text = (rank >= 11 || rank == 1) ? rStr + sStr : sStr;
            centerText.fontSize = (rank >= 11 || rank == 1) ? 42 : 56;
            centerText.color = new Color(col.r, col.g, col.b, 0.9f);
        }
        else
        {
            bg.color = new Color(0.12f, 0.28f, 0.58f);
            if (backPattern != null) backPattern.SetActive(true);
            if (frontFrame != null) frontFrame.SetActive(false);

            topCornerText.text = "";
            bottomCornerText.text = "";
            centerText.text = "";
        }
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (!isFaceUp) return;
        parentAfterDrag = transform.parent;
        draggedStack.Clear();

        for (int i = transform.GetSiblingIndex(); i != parentAfterDrag.childCount; i++)
        {
            CardItem ci = (CardItem)parentAfterDrag.GetChild(i).GetComponent(typeof(CardItem));
            if (ci != null) draggedStack.Add(ci);
        }

        foreach (CardItem c in draggedStack)
        {
            c.transform.SetParent(canvas.transform);
            c.transform.SetAsLastSibling();
            c.transform.localScale = new Vector3(1.06f, 1.06f, 1f);
            if (c.shadow != null) c.shadow.effectDistance = new Vector2(8, -10);
            c.cg.blocksRaycasts = false;
        }
        cg.blocksRaycasts = false;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!isFaceUp) return;
        for (int i = 0; i != draggedStack.Count; i++)
        {
            CardItem c = (CardItem)draggedStack[i];
            c.transform.position = eventData.position + new Vector2(0, -i * 36f);
        }
    }


    public void OnEndDrag(PointerEventData eventData)
    {
        if (!isFaceUp) return;
        SlotZone zone = parentAfterDrag.GetComponent<SlotZone>();
        foreach (CardItem c in draggedStack)
        {
            c.transform.SetParent(parentAfterDrag);
            c.transform.localScale = Vector3.one;
            if (c.shadow != null) c.shadow.effectDistance = new Vector2(2, -3);
            c.cg.blocksRaycasts = true;
            if (parentAfterDrag.name == "WastePile" || (zone != null && zone.isFoundation))
            {
                RectTransform rt = (RectTransform)c.GetComponent(typeof(RectTransform));
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = Vector2.zero;
            }

        }
        if (zone != null && !zone.isFoundation)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)parentAfterDrag);
        }
        cg.blocksRaycasts = true;
        draggedStack.Clear();
    }
}
    

