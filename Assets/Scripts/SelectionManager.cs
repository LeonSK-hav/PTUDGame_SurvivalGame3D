using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class SelectionManager : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private GameObject interaction_Info_UI;
    private Text interaction_text;
    private TMP_Text interaction_tmp_text;

    [Header("Interaction Settings")]
    [SerializeField, Min(0f)] private float interactDistance = 5f;
    [SerializeField] private LayerMask interactionLayers = ~0;

    private void Start()
    {
        if (interaction_Info_UI != null)
        {
            interaction_tmp_text = interaction_Info_UI.GetComponentInChildren<TMP_Text>(true);
            interaction_text = interaction_Info_UI.GetComponentInChildren<Text>(true);

            if (interaction_tmp_text == null && interaction_text == null)
            {
                Debug.LogError("SelectionManager: Không tìm thấy component Text hoặc TextMeshProUGUI trên interaction_Info_UI!", this);
            }

            interaction_Info_UI.SetActive(false);
        }
        else
        {
            Debug.LogError("SelectionManager: interaction_Info_UI chưa được gán trong Inspector!", this);
        }
    }

    void Update()
    {
        if (interaction_Info_UI == null || (interaction_tmp_text == null && interaction_text == null))
            return;

        Camera cam = Camera.main;
        if (cam == null)
            return;

        // Raycast từ giữa màn hình (vị trí chấm đỏ / crosshair), bỏ qua các Trigger collider
        Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, interactDistance, interactionLayers, QueryTriggerInteraction.Ignore))
        {
            var interactable = hit.collider.GetComponentInParent<InteractableObject>();

            if (interactable != null)
            {
                SetInteractionText(interactable.GetItemName());
                if (!interaction_Info_UI.activeSelf)
                    interaction_Info_UI.SetActive(true);
            }
            else
            {
                if (interaction_Info_UI.activeSelf)
                    interaction_Info_UI.SetActive(false);
            }
        }
        else
        {
            if (interaction_Info_UI.activeSelf)
                interaction_Info_UI.SetActive(false);
        }
    }

    private void SetInteractionText(string text)
    {
        if (interaction_tmp_text != null)
            interaction_tmp_text.text = text;
        if (interaction_text != null)
            interaction_text.text = text;
    }
}
