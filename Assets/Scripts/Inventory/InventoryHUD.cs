using System;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;


namespace LuckyNumber
{
    public class InventoryHUD : MonoBehaviour
    {
        [Header("References")] 
        [SerializeField] private OmenCollectionBuffer inventory;

        [SerializeField] private GameObject inventoryPanel;

        [SerializeField] private Image[] slotBackgrounds = new Image[4];
        [SerializeField] private Image[] itemIcons = new Image[4];
        [SerializeField] private TMP_Text[] descriptions = new TMP_Text[4];
        
        [Header("Slot Colors")]
        [SerializeField] private Color normalColor =  new Color(0.15f, 0.15f, 0.15f, 0.8f);
        [SerializeField] private Color selectedColor =  new Color(0.5f, 0.37f, 0.12f, 0.95f);

        private int _selectedSlots;

        private void OnEnable()
        {
            GameEvents.InventoryChanged += Refresh;
        }
        private void OnDisable()
        {
            GameEvents.InventoryChanged -= Refresh;
        }

        private void Start()
        {
            SetOpen(false);
        }

        public void SetOpen(bool open)
        {
            if(inventoryPanel != null)
            {
                inventoryPanel.SetActive(open);
            }

            Refresh();
        }

        public void SelectSlot(int index)
        {
            _selectedSlots = Mathf.Clamp(index,0, 3);
            Refresh();
        }

        public void Refresh()
        {
            if (inventory == null)
            {
                return;
            }

            for (int i = 0; i < 4; i++)
            {
                OmenInteractable item = inventory.GetSlot(i);
                if (descriptions[i] != null)
                {
                    descriptions[i].text = item == null
                        ? "Empty"
                        : item.Description;
                }

                if (slotBackgrounds[i] != null)
                {
                    slotBackgrounds[i].color =
                        i == _selectedSlots
                            ? selectedColor
                            : normalColor;
                }
                if(itemIcons[i] != null)
                {
                    Sprite icon = item == null
                        ? null
                        : item.InventoryIcon;

                    itemIcons[i].sprite = icon;
                    itemIcons[i].enabled = icon != null;
                }
            }
        }
    }
}