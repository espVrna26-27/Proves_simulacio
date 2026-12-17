using UnityEngine;

[RequireComponent(typeof(Collider))]
public sealed class HotZoneTrigger : MonoBehaviour
{
    public InteriorTeamController equipo;
    [Tooltip("Linia que dibuixa el radi de seguretat al voltant del portal.")]
    public LineRenderer perimetroPortal;
    [SerializeField] private float radioPortal = 15f;
    [SerializeField] private Vector3 centroPortalEntrada = new Vector3(12.5f, 0f, 0f);

    private Collider hotZone;
    private Vector3 centroPortal;
    private PlayerController playerActual;
    private CharacterController controller;

    private void Awake()
    {
        hotZone = GetComponent<Collider>();
        centroPortal = perimetroPortal != null ? perimetroPortal.bounds.center : centroPortalEntrada;
    }

    public bool EsZonaCaliente(Vector3 posicion)
    {
        Vector2 distance = new Vector2(posicion.x - centroPortal.x, posicion.z - centroPortal.z);
        if (distance.sqrMagnitude < radioPortal * radioPortal) return true;
        return hotZone != null && hotZone.enabled && hotZone.bounds.Contains(posicion) &&
               hotZone.ClosestPoint(posicion) == posicion;
    }

    public Vector3 PuntoExterior(Vector3 punto, float margen) => ExteriorPoint(punto, margen);

    public Vector3 ExteriorPoint(Vector3 point, float margin)
    {
        margin = Mathf.Max(0f, margin);
        for (int i = 0; i < 2; i++)
        {
            Vector2 distance = new Vector2(point.x - centroPortal.x, point.z - centroPortal.z);
            float min = radioPortal + margin;
            if (distance.sqrMagnitude < min * min)
            {
                Vector2 direction = distance.sqrMagnitude > 0.0001f ? distance.normalized : Vector2.right;
                point.x = centroPortal.x + direction.x * min;
                point.z = centroPortal.z + direction.y * min;
            }
            if (hotZone == null || !hotZone.enabled) continue;
            Bounds limits = hotZone.bounds;
            float left = limits.min.x - margin, right = limits.max.x + margin;
            float behind = limits.min.z - margin, delante = limits.max.z + margin;
            if (point.x <= left || point.x >= right || point.z <= behind || point.z >= delante) continue;
            float di = point.x - left, dd = right - point.x;
            float dt = point.z - behind, da = delante - point.z;
            float distanceMin = Mathf.Min(Mathf.Min(di, dd), Mathf.Min(dt, da));
            if (distanceMin == dd) point.x = right;
            else if (distanceMin == di) point.x = left;
            else if (distanceMin == dt) point.z = behind;
            else point.z = delante;
        }
        return point;
    }

    private void FixedUpdate()
    {
        PlayerController player = PlayerController.Instance;
        if (player == null || hotZone == null || !hotZone.enabled) return;
        if (playerActual != player)
        {
            playerActual = player;
            controller = player.GetComponent<CharacterController>();
        }
        if (controller != null && controller.enabled && EsZonaCaliente(player.transform.position))
            IsPlayerColliding(controller);
    }

    private void OnTriggerEnter(Collider other) { IsPlayerColliding(other); }
    private void OnTriggerStay(Collider other) { IsPlayerColliding(other); }

    private void IsPlayerColliding(Collider other)
    {
        MissionManager manager = MissionManager.Instance;
        if (!other.CompareTag("Player") || manager == null || manager.PartidaTerminada || manager.AutobombaEnMovimiento) return;
        if (equipo == null || !equipo.TieneAcompanante(other)) manager.PerderPorEntrarSolo();
    }
    public static Vector3 SituarFueraZonaCaliente(HotZoneTrigger zonaCaliente, Vector3 punto, float margen)
    {
        return zonaCaliente != null ? zonaCaliente.ExteriorPoint(punto, margen) : punto;
    }
}
