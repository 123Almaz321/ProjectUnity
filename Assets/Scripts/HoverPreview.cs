using UnityEngine;

public class HoverPreview : MonoBehaviour
{
    public static HoverPreview Instance { get; private set; }

    [SerializeField] private GameObject catX;
    [SerializeField] private GameObject catO;
    [SerializeField] private GameObject signX;
    [SerializeField] private GameObject signO;

    [SerializeField] private Vector3 catOffset = new Vector3(0f, 0.1f, 0f);
    [SerializeField] private Vector3 signOffset = new Vector3(0f, 1.6f, 0f);
    [SerializeField] private float signSpinSpeed = 90f;
    [SerializeField] private bool catFacesCamera = true;

    private Transform _tile;
    private int _player;

    private void Awake()
    {
        Instance = this;
        HideAll();
    }

    public void Show(Transform tile, int player)
    {
        _tile = tile;
        _player = player;

        SetActive(catX, player == 1);
        SetActive(signX, player == 1);
        SetActive(catO, player == 2);
        SetActive(signO, player == 2);

        LateUpdate();
    }

    public void Hide(Transform tile)
    {
        if (_tile != tile)
            return;

        _tile = null;
        HideAll();
    }

    private void LateUpdate()
    {
        if (_tile == null)
            return;

        GameObject cat = _player == 1 ? catX : catO;
        GameObject sign = _player == 1 ? signX : signO;

        if (cat != null)
        {
            cat.transform.position = _tile.position + catOffset;

            if (catFacesCamera && Camera.main != null)
            {
                Vector3 toCamera = Camera.main.transform.position - cat.transform.position;
                toCamera.y = 0f;
                if (toCamera.sqrMagnitude > 0.001f)
                    cat.transform.rotation = Quaternion.LookRotation(toCamera);
            }
        }

        if (sign != null)
        {
            sign.transform.position = _tile.position + signOffset;
            sign.transform.Rotate(Vector3.up, signSpinSpeed * Time.deltaTime, Space.World);
        }
    }

    private void HideAll()
    {
        SetActive(catX, false);
        SetActive(catO, false);
        SetActive(signX, false);
        SetActive(signO, false);
    }

    private void SetActive(GameObject obj, bool active)
    {
        if (obj != null && obj.activeSelf != active)
            obj.SetActive(active);
    }
}