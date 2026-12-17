using System.Collections;
using UnityEngine;

public class VehicleManager : MonoBehaviour
{
    private MissionManager manager;
    internal AutoescalaDeployment DespliegueAutoescala;
    internal bool ModeloAutoescalaPreparado;
    private bool limitesAutoescalaPreparados;
    private bool limitesAutobombaPreparados;
    private Vector3 centroAutoescalaRelativo;
    private Vector3 extensionAutoescala;
    private Vector3 centroAutobombaRelativo;
    private Vector3 extensionAutobomba;

    private Renderer cabinaAutobomba;
    private Renderer distintivoPuertaAutobomba;
    private Coroutine llegadaAutoescala;
    private Coroutine viajeAutobomba;
    private PlayerController jugadorViaje;
    private Transform camaraViaje, padreCamaraOriginal;
    private Vector3 posicionCamaraOriginal, posicionJugadorRelativa;
    private Quaternion rotacionCamaraOriginal;
    private Collider[] collidersJugador;
    private bool[] estadoCollidersJugador;

    public bool AutobombaEnMovimiento => viajeAutobomba != null;
    public bool AutoescalaEnMovimiento => llegadaAutoescala != null;
    public void Configurar(MissionManager origen) { manager = origen; }

    public bool TryObtenerLimites(Transform raiz, out Bounds limites)
    {
        limites = new Bounds();
        bool encontrado = false;
        foreach (Renderer pieza in raiz.GetComponentsInChildren<Renderer>())
        {
            if (!pieza.enabled || pieza.bounds.size.sqrMagnitude < 0.0001f) continue;
            if (!encontrado) { limites = pieza.bounds; encontrado = true; }
            else limites.Encapsulate(pieza.bounds);
        }
        return encontrado;
    }

    public int IndiceAutobomba(string decision)
    {
        switch (decision)
        {
            case "d1_parar_abans_volta": case "d3_autobomba_20m": return 0;
            case "d1_parar_davant_portal": case "d3_autobomba_8_10m": return 1;
            case "d1_enviar_binomi_escala": case "d3_autobomba_portal": return 2;
            case "d1_esperar_autoescala": case "d3_autobomba_darrere": return 3;
            default: return -1;
        }
    }

    internal void IniciarViajeAutobomba(Vector3 destinoLocal, bool primeraLlegada)
    {
        CancelarViajeAutobomba();
        if (primeraLlegada)
            manager.autobomba.transform.localPosition = destinoLocal - Vector3.forward * Mathf.Max(0f, manager.distanciaEntradaAutobomba);
        Vector3 inicio = manager.autobomba.transform.localPosition;
        if ((inicio - destinoLocal).sqrMagnitude < 0.0001f)
        {
            if (manager.StepActualId == "step_emplacament_autobomba")
                viajeAutobomba = StartCoroutine(CompletarEstacionamientoSinMovimiento(manager.DecisionActualId));
            return;
        }

        PrepararJugadorParaViaje();
        viajeAutobomba = StartCoroutine(MoverAutobomba(inicio, destinoLocal));
    }

    internal void PrepararVistaInicial(Vector3 destinoReferencia)
    {
        CancelarViajeAutobomba();
        manager.autobomba.SetActive(true);
        manager.autobomba.transform.localPosition = destinoReferencia -
            Vector3.forward * Mathf.Max(0f, manager.distanciaEntradaAutobomba);
        PrepararJugadorParaViaje();
    }

    private void PrepararJugadorParaViaje()
    {
        jugadorViaje = PlayerController.Instance;
        if (jugadorViaje != null)
        {
            jugadorViaje.EnViajeAutobomba = true;
            collidersJugador = jugadorViaje.GetComponentsInChildren<Collider>(true);
            estadoCollidersJugador = new bool[collidersJugador.Length];
            for (int i = 0; i < collidersJugador.Length; i++)
            {
                estadoCollidersJugador[i] = collidersJugador[i].enabled;
                collidersJugador[i].enabled = false;
            }
            // El jugador viaja junto al vehiculo y baja cerca de la puerta, sin tocar el objetivo.
            if (TryObtenerPuertaAutobomba(out Vector3 puerta))
                posicionJugadorRelativa = new Vector3(puerta.x - 0.5f - manager.autobomba.transform.position.x, 0f,
                    puerta.z - 3f - manager.autobomba.transform.position.z);
            else posicionJugadorRelativa = new Vector3(-3f, 0f, 0f);
            Vector3 juntoVehiculo = manager.autobomba.transform.position + posicionJugadorRelativa;
            juntoVehiculo.y = jugadorViaje.transform.position.y;
            jugadorViaje.transform.position = juntoVehiculo;
            camaraViaje = jugadorViaje.cameraTx;
            if (camaraViaje != null)
            {
                padreCamaraOriginal = camaraViaje.parent;
                posicionCamaraOriginal = camaraViaje.localPosition;
                rotacionCamaraOriginal = camaraViaje.localRotation;
                camaraViaje.SetParent(manager.autobomba.transform, true);
                Vector3 vista = manager.autobomba.transform.position + new Vector3(-0.9f, 1.7f, 3.6f);
                if (cabinaAutobomba != null)
                {
                    Bounds cabina = cabinaAutobomba.bounds;
                    vista = new Vector3(cabina.min.x + 0.85f, cabina.center.y + 0.55f, cabina.max.z - 0.8f);
                }
                camaraViaje.position = vista;
                camaraViaje.rotation = Quaternion.LookRotation(Vector3.forward, Vector3.up);
            }
        }
    }

    private IEnumerator MoverAutobomba(Vector3 inicio, Vector3 destino)
    {
        string decisionViaje = manager.DecisionActualId;
        float duracion = Mathf.Max(0.01f, manager.duracionViajeAutobomba);
        float tiempo = 0f;
        while (tiempo < duracion)
        {
            yield return null;
            tiempo += Time.deltaTime;
            float progreso = Mathf.Clamp01(tiempo / duracion);
            manager.autobomba.transform.localPosition = Vector3.Lerp(inicio, destino, progreso * (2f - progreso));
            if (jugadorViaje != null)
            {
                Vector3 posicion = manager.autobomba.transform.position + posicionJugadorRelativa;
                posicion.y = jugadorViaje.transform.position.y;
                jugadorViaje.transform.position = posicion;
            }
        }
        manager.autobomba.transform.localPosition = destino;
        if (jugadorViaje != null)
            jugadorViaje.transform.position = HotZoneTrigger.SituarFueraZonaCaliente(manager.zonaCaliente, jugadorViaje.transform.position, 2f);
        FinalizarViajeAutobomba();
        CompletarEstacionamiento(decisionViaje);
    }

    private IEnumerator CompletarEstacionamientoSinMovimiento(string decision)
    {
        yield return null;
        viajeAutobomba = null;
        CompletarEstacionamiento(decision);
    }

    private void CompletarEstacionamiento(string decision)
    {
        if (manager.StepActualId == "step_emplacament_autobomba" && !string.IsNullOrEmpty(decision) &&
            manager.DecisionActualId == decision && manager.pasoSiguienteId == "step_emplacament_autoescala")
            manager.AvanzarAlSiguientePaso();
    }

    internal void CancelarViajeAutobomba()
    {
        if (viajeAutobomba != null) StopCoroutine(viajeAutobomba);
        if (viajeAutobomba != null || jugadorViaje != null || camaraViaje != null)
            FinalizarViajeAutobomba();
    }

    private void FinalizarViajeAutobomba()
    {
        if (camaraViaje != null)
        {
            camaraViaje.SetParent(padreCamaraOriginal, false);
            camaraViaje.localPosition = posicionCamaraOriginal;
            camaraViaje.localRotation = rotacionCamaraOriginal;
        }
        camaraViaje = null;
        if (jugadorViaje != null) jugadorViaje.EnViajeAutobomba = false;
        if (collidersJugador != null)
            for (int i = 0; i < collidersJugador.Length; i++)
                if (collidersJugador[i] != null) collidersJugador[i].enabled = estadoCollidersJugador[i];
        collidersJugador = null;
        estadoCollidersJugador = null;
        jugadorViaje = null;
        viajeAutobomba = null;
    }

    internal void IniciarLlegadaAutoescala()
    {
        if (manager.autoescala == null || !manager.autoescala.activeInHierarchy) return;
        CancelarLlegadaAutoescala();
        Vector3 destino = manager.autoescala.transform.position;
        // Entra por el lado del destino que queda mas alejado de la autobomba.
        float sentido = manager.autobomba != null && destino.z <= manager.autobomba.transform.position.z ? -1f : 1f;
        Vector3 inicio = destino + Vector3.forward * (sentido * Mathf.Max(0f, manager.distanciaLlegadaAutoescala));
        Collider objetivo = manager.objetivoCompartido != null ? manager.objetivoCompartido.GetComponent<Collider>() : null;
        if (objetivo != null) objetivo.enabled = false;
        if (manager.objetivoCompartido != null) manager.objetivoCompartido.enabled = false;
        manager.autoescala.transform.position = inicio;
        llegadaAutoescala = StartCoroutine(MoverAutoescala(inicio, destino));
    }

    private IEnumerator MoverAutoescala(Vector3 inicio, Vector3 destino)
    {
        float duracion = Mathf.Max(0.01f, manager.duracionLlegadaAutoescala);
        float tiempo = 0f;
        while (tiempo < duracion)
        {
            yield return null;
            tiempo += Time.deltaTime;
            float progreso = Mathf.Clamp01(tiempo / duracion);
            // Una pequena desaceleracion al llegar al punto elegido.
            float suave = progreso * (2f - progreso);
            manager.autoescala.transform.position = Vector3.Lerp(inicio, destino, suave);
        }
        manager.autoescala.transform.position = destino;
        llegadaAutoescala = null;
        RestaurarObjetivoLlegada();
    }

    internal void CancelarLlegadaAutoescala()
    {
        if (llegadaAutoescala == null) return;
        StopCoroutine(llegadaAutoescala);
        llegadaAutoescala = null;
        RestaurarObjetivoLlegada();
    }

    private void RestaurarObjetivoLlegada()
    {
        if (manager.objetivoCompartido == null) return;
        Collider objetivo = manager.objetivoCompartido.GetComponent<Collider>();
        if (objetivo != null) objetivo.enabled = true;
        manager.objetivoCompartido.enabled = true;
    }

    private void OnEnable()
    {
        if (manager == null) manager = GetComponent<MissionManager>();
    }

    private void OnDisable()
    {
        CancelarViajeAutobomba();
        CancelarLlegadaAutoescala();
    }
    internal bool TryObtenerPuertaAutobomba(out Vector3 posicion)
    {
        posicion = Vector3.zero;
        if (manager.autobomba == null || !manager.autobomba.activeInHierarchy) return false;
        if (cabinaAutobomba == null)
        {
            foreach (Renderer pieza in manager.autobomba.GetComponentsInChildren<Renderer>())
            {
                string nombre = pieza.name.ToLowerInvariant();
                if (nombre == "cabina") cabinaAutobomba = pieza;
                if (distintivoPuertaAutobomba == null && nombre.Contains("pegatina bombers") && !nombre.Contains("frontal"))
                    distintivoPuertaAutobomba = pieza;
            }
        }
        if (cabinaAutobomba == null) return false;
        Bounds cabina = cabinaAutobomba.bounds;
        // El lateral izquierdo del modelo corresponde a la puerta del conductor.
        posicion = new Vector3(cabina.min.x - 0.7f, manager.autobomba.transform.position.y,
            distintivoPuertaAutobomba != null ? distintivoPuertaAutobomba.bounds.center.z : cabina.center.z);
        return true;
    }

    internal Vector3 PosicionJuntoAutoescala()
    {
        Vector3 punto = manager.autoescala.transform.position + Vector3.right * 3.5f;
        Renderer cabina = DespliegueAutoescala != null ? DespliegueAutoescala.Cabina : null;
        if (cabina == null || !cabina.gameObject.activeInHierarchy) return punto;

        Bounds limites = cabina.bounds;
        float derecha = limites.max.x + 1.5f;
        float izquierda = limites.min.x - 1.5f;
        float xAutobomba = manager.autobomba != null ? manager.autobomba.transform.position.x : limites.center.x;
        punto.x = Mathf.Abs(derecha - xAutobomba) >= Mathf.Abs(izquierda - xAutobomba) ? derecha : izquierda;
        punto.z = limites.center.z;
        return punto;
    }
    internal void PrepararModeloAutoescala()
    {
        if (manager.autoescala == null || manager.modeloAutoescala == null) return;
        DespliegueAutoescala = manager.autoescala.GetComponent<AutoescalaDeployment>();
        if (DespliegueAutoescala == null || !DespliegueAutoescala.Inicializar(manager.modeloAutoescala.transform)) return;
        if (TryObtenerLimites(manager.modeloAutoescala.transform, out Bounds limites))
        {
            centroAutoescalaRelativo = limites.center - manager.autoescala.transform.position;
            extensionAutoescala = limites.extents;
            limitesAutoescalaPreparados = true;
        }
        ModeloAutoescalaPreparado = true;
    }

    internal void SepararVehiculosSiEsNecesario(string decisionAutoescala)
    {
        if (!limitesAutoescalaPreparados || manager.autobomba == null || !manager.autobomba.activeInHierarchy) return;
        if (!limitesAutobombaPreparados && TryObtenerLimites(manager.autobomba.transform, out Bounds limites))
        {
            centroAutobombaRelativo = limites.center - manager.autobomba.transform.position;
            extensionAutobomba = limites.extents;
            limitesAutobombaPreparados = true;
        }
        if (!limitesAutobombaPreparados) return;

        Vector3 centroBomba = manager.autobomba.transform.position + centroAutobombaRelativo;
        Vector3 centroEscala = manager.autoescala.transform.position + centroAutoescalaRelativo;
        float distanciaX = Mathf.Abs(centroEscala.x - centroBomba.x) - extensionAutoescala.x - extensionAutobomba.x;
        float distanciaZ = Mathf.Abs(centroEscala.z - centroBomba.z) - extensionAutoescala.z - extensionAutobomba.z;
        // La opcion de aparcar al lado sigue siendo cercana, pero deja un paso libre.
        float margen = decisionAutoescala == "d4_aea_costat_autobomba" ? 1.2f : 3f;
        if (distanciaX >= margen || distanciaZ >= margen) return;

        float direccion = centroEscala.z <= centroBomba.z ? -1f : 1f;
        manager.autoescala.transform.position += Vector3.forward * (direccion * (margen - distanciaZ));
    }
}
