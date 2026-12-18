using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class ShopUIManager : MonoBehaviour
{
    [Header("Shop Panels")]
    public GameObject shopMainCanvas;   // Cửa sổ tổng của Shop (Panel bọc ngoài cùng)
    public GameObject buyPanel;         // Panel giao diện Mua
    public GameObject sellPanel;        // Panel giao diện Bán
    public GameObject detailBuyPanel;         // Panel giao diện Mua
    public GameObject detailSellPanel;        // Panel giao diện Bán

    [Header("References")]
    public ShopManager buyShopManager;  // Script ShopManager nằm ở Panel Mua
    public ShopManager sellShopManager; // Script ShopManager nằm ở Panel Bán

    void Start()
    {
        // Đảm bảo ban đầu shop đóng lại
        if (shopMainCanvas != null)
        {
            shopMainCanvas.SetActive(false);
        }
    }

    // --- HÀM GỌI KHI MỞ SHOP (Gắn vào nút Mở Shop ngoài game) ---
    public void OpenShop()
    {
        HideAllDetailPanels();
        if (shopMainCanvas != null)
        {
            shopMainCanvas.SetActive(true);
            AlignShopTitle();
            if (UIManager.Instance != null)
            {
                UIManager.Instance.SetUIOpen(shopMainCanvas, true);


            }
        }
        

        // Mặc định hiển thị giao diện Mua trước tiên
       ShowBuyPanel();
    }

    private void AlignShopTitle()
    {
        if (shopMainCanvas == null) return;

        TMPro.TextMeshProUGUI[] titles = shopMainCanvas.GetComponentsInChildren<TMPro.TextMeshProUGUI>(true);
        foreach (TMPro.TextMeshProUGUI title in titles)
        {
            if (title == null) continue;
            string text = title.text.Trim().ToUpperInvariant();
            if (text != "SHOP") continue;

            title.alignment = TMPro.TextAlignmentOptions.Center;
            title.enableWordWrapping = false;
            RectTransform rt = title.rectTransform;
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, -48f);
        }
    }

    // --- HÀM GỌI KHI ĐÓNG SHOP (Gắn vào nút Close/Exit Shop) ---
    public void CloseShop()
    {
       HideAllDetailPanels();
        if (shopMainCanvas != null)
        {
            shopMainCanvas.SetActive(false);
            if (UIManager.Instance != null)
            {
                UIManager.Instance.SetUIOpen(shopMainCanvas, false);
            }
        }
    }

    // --- CHUYỂN SANG GIAO DIỆN MUA ---
    public void ShowBuyPanel()
    {
        HideAllDetailPanels();
        if (buyPanel != null) buyPanel.SetActive(true);
        if (sellPanel != null) sellPanel.SetActive(false);
        
        // Kích hoạt dữ liệu shop mua nếu cần
        if (buyShopManager != null)
        {
            buyShopManager.enabled = true;
        }
    }

    // --- CHUYỂN SANG GIAO DIỆN BÁN ---
    public void ShowSellPanel()
    {
      
        if (buyPanel != null) buyPanel.SetActive(false);
        if (sellPanel != null) sellPanel.SetActive(true);
        HideAllDetailPanels();

        // Bật script Shop Bán và ÉP buộc đồng bộ ngay lập tức dữ liệu từ Inventory qua
        if (sellShopManager != null)
        {
            sellShopManager.enabled = true;
            sellShopManager.SyncShopItemsFromInventory(); // Quét sạch balo đưa vào shop bán
        }
    }
    public void HideAllDetailPanels()
    {
        if (detailBuyPanel != null) detailBuyPanel.SetActive(false);
        if (detailSellPanel != null) detailSellPanel.SetActive(false);
    }

    public void ShowDetailForMode(bool isBuyMode)
    {
        if (isBuyMode)
        {
            if (detailBuyPanel != null) detailBuyPanel.SetActive(true);
            if (detailSellPanel != null) detailSellPanel.SetActive(false);
        }
        else
        {
            if (detailBuyPanel != null) detailBuyPanel.SetActive(false);
            if (detailSellPanel != null) detailSellPanel.SetActive(true);
        }
    }
}