using UnityEngine;

[RequireComponent(typeof(Collider))]
public sealed class HotZoneTrigger : MonoBehaviour
{
    public InteriorTeamController equipo;
    [Tooltip("Linia que dibuixa el radi de seguretat al voltant del portal.")]
    public LineRenderer perimetroPortal;
    [SerializeField] private float radioPortal = 15f;
    [SerializeField] private Vector3 centroPortalAlternativo = new Vector3(12.5f, 0f, 0f);

    private Collider volumen;
    private Vector3 centroPortal;
    private PlayerController jugadorActual;
    private CharacterController controladorJugador;

    private void Awake()
    {
        volumen = GetComponent<Collider>();
        centroPortal = perimetroPortal != null ? perimetroPortal.bounds.center : centroPortalAlternativo;
    }

    public bool EsZonaCaliente(Vector3 posicion)
    {
        Vector2 distancia = new Vector2(posicion.x - centroPortal.x, posicion.z - centroPortal.z);
        if (distancia.sqrMagnitude < radioPortal * radioPortal) return true;
        return volumen != null && volumen.enabled && volumen.bounds.Contains(posicion) &&
               volumen.ClosestPoint(posicion) == posicion;
    }

    // Mantiene las acciones exteriores fuera del radio y del volumen del edificio.
    public Vector3 PuntoExterior(Vector3 punto, float margen)
    {
        margen = Mathf.Max(0f, margen);
        for (int i = 0; i < 2; i++)
        {
            Vector2 distancia = new Vector2(punto.x - centroPortal.x, punto.z - centroPortal.z);
            float minimo = radioPortal + margen;
            if (distancia.sqrMagnitude < minimo * minimo)
            {
                Vector2 direccion = distancia.sqrMagnitude > 0.0001f ? distancia.normalized : Vector2.right;
                punto.x = centroPortal.x + direccion.x * minimo;
                punto.z = centroPortal.z + direccion.y * minimo;
            }
            if (volumen == null || !volumen.enabled) continue;
            Bounds limites = volumen.bounds;
            float izquierda = limites.min.x - margen, derecha = limites.max.x + margen;
            float detras = limites.min.z - margen, delante = limites.max.z + margen;
            if (punto.x <= izquierda || punto.x >= derecha || punto.z <= detras || punto.z >= delante) continue;
            float di = punto.x - izquierda, dd = derecha - punto.x;
            float dt = punto.z - detras, da = delante - punto.z;
            float distanciaMinima = Mathf.Min(Mathf.Min(di, dd), Mathf.Min(dt, da));
            if (distanciaMinima == dd) punto.x = derecha;
            else if (distanciaMinima == di) punto.x = izquierda;
            else if (distanciaMinima == dt) punto.z = detras;
            else punto.z = delante;
        }
        return punto;
    }

    private void FixedUpdate()
    {
        PlayerController jugador = PlayerController.Instance;
        if (jugador == null || volumen == null || !volumen.enabled) return;
        if (jugadorActual != jugador)
        {
            jugadorActual = jugador;
            controladorJugador = jugador.GetComponent<CharacterController>();
        }
        if (controladorJugador != null && controladorJugador.enabled && EsZonaCaliente(jugador.transform.position))
            Comprobar(controladorJugador);
    }

    private void OnTriggerEnter(Collider other) { Comprobar(other); }
    private void OnTriggerStay(Collider other) { Comprobar(other); }

    private void Comprobar(Collider other)
    {
        DecisionsUIManager manager = DecisionsUIManager.Instance;
        if (!other.CompareTag("Player") || manager == null || manager.PartidaTerminada || manager.AutobombaEnMovimiento) return;
        if (equipo == null || !equipo.TieneAcompanante(other)) manager.PerderPorEntrarSolo();
    }
}
