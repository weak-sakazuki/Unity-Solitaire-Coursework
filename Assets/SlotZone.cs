using UnityEngine;
using UnityEngine.EventSystems;

public class SlotZone : MonoBehaviour, IDropHandler
{
    public bool isFoundation;

    public void OnDrop(PointerEventData eventData)
    {
        CardItem dropped = eventData.pointerDrag != null ? eventData.pointerDrag.GetComponent<CardItem>() : null;
        if (dropped == null || !dropped.isFaceUp) return;
        if (isFoundation && dropped.draggedStack.Count > 1) return;

        if (CanAccept(dropped))
        {
            Transform oldParent = dropped.parentAfterDrag;
            dropped.parentAfterDrag = transform;

            CardItem lastInOld = null;
            foreach (Transform child in oldParent)
            {
                CardItem ci = child.GetComponent<CardItem>();
                if (ci != null) lastInOld = ci;
            }
            if (lastInOld != null && !lastInOld.isFaceUp)
                lastInOld.SetFaceUp(true);

            SolitaireAutoBuilder.Instance.AddMove();
        }
    }

    private bool CanAccept(CardItem card)
    {
        CardItem topCard = null;
        foreach (Transform child in transform)
        {
            CardItem ci = child.GetComponent<CardItem>();
            if (ci != null) topCard = ci;
        }

        if (isFoundation)
        {
            if (topCard == null) return card.rank == 1;
            return topCard.suit == card.suit && card.rank == topCard.rank + 1;
        }
        else
        {
            if (topCard == null) return card.rank == 13;
            return topCard.IsRed != card.IsRed && card.rank == topCard.rank - 1;
        }
    }
}
