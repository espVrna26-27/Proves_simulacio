using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class PoliceManager : MonoBehaviour
{
    private MissionManager manager;
    private Transform[] salidasPolicia, rutaPoliciaDelante, rutaPoliciaDetras, modelosPolicia;
    private float escalaInicialPolicia;
    private GameObject cochePolicia;
    private Transform[] policiasCalle;
    private GameObject[] barrerasCalle;
    private ObjectiveTrigger accesoSeguridadDelante, accesoSeguridadDetras;
    private float velocidadPolicia;
    private readonly Coroutine[] rutasPolicia = new Coroutine[2];
    private readonly int[] fasesPolicia = new int[2];
    private readonly Vector3[] escalaPoliciaOriginal = new Vector3[2];

    public void Configurar(MissionManager origen, GameObject coche, Transform[] policias,
        GameObject[] barreras, ObjectiveTrigger delante, ObjectiveTrigger detras, float velocidad)
    {
        manager = origen;
        cochePolicia = coche;
        policiasCalle = policias;
        barrerasCalle = barreras;
        accesoSeguridadDelante = delante;
        accesoSeguridadDetras = detras;
        velocidadPolicia = velocidad;
        salidasPolicia = origen.salidasPolicia;
        rutaPoliciaDelante = origen.rutaPoliciaDelante;
        rutaPoliciaDetras = origen.rutaPoliciaDetras;
        modelosPolicia = origen.modelosPolicia;
        escalaInicialPolicia = origen.escalaInicialPolicia;
        for (int i = 0; i < escalaPoliciaOriginal.Length; i++)
            if (modelosPolicia != null && i < modelosPolicia.Length && modelosPolicia[i] != null)
                escalaPoliciaOriginal[i] = modelosPolicia[i].localScale;
    }

    public void ReanudarPolicias()
    {
        if (manager == null || manager.StepActualId != "step_seguretat_inicial" ||
            manager.DecisionActualId != "d5_seguretat_completa" || !PoliciaDisponible()) return;
        for (int i = 0; i < 2; i++)
            if (policiasCalle[i].gameObject.activeSelf && !barrerasCalle[i].activeSelf && rutasPolicia[i] == null)
                rutasPolicia[i] = StartCoroutine(MoverPolicia(i));
    }
    public bool PoliciaDisponible()
    {
        return cochePolicia != null && policiasCalle != null && policiasCalle.Length >= 2 &&
               barrerasCalle != null && barrerasCalle.Length >= 2 &&
               policiasCalle[0] != null && policiasCalle[1] != null && barrerasCalle[0] != null && barrerasCalle[1] != null &&
               salidasPolicia != null && salidasPolicia.Length >= 2 && salidasPolicia[0] != null && salidasPolicia[1] != null &&
               modelosPolicia != null && modelosPolicia.Length >= 2 && modelosPolicia[0] != null && modelosPolicia[1] != null;
    }

    public void ConfigurarPuntosPolicia(bool automaticos)
    {
        foreach (ObjectiveTrigger punto in new[] { accesoSeguridadDelante, accesoSeguridadDetras })
        {
            if (punto == null) continue;
            punto.gestionadoPorPolicia = automaticos;
            Renderer visual = punto.GetComponent<Renderer>();
            if (visual != null) visual.enabled = !automaticos;
        }
    }

    public void DetenerPolicias()
    {
        for (int i = 0; i < rutasPolicia.Length; i++)
        {
            if (rutasPolicia[i] != null)
                StopCoroutine(rutasPolicia[i]);
            
            rutasPolicia[i] = null;

            if (policiasCalle != null && i < policiasCalle.Length && policiasCalle[i] != null)
            {
                NavMeshAgent agente = policiasCalle[i].GetComponent<NavMeshAgent>();

                if (agente != null && agente.isActiveAndEnabled && agente.isOnNavMesh)
                    agente.ResetPath();
            }
        }
    }

    public void OcultarPolicias()
    {
        DetenerPolicias();
        if (cochePolicia != null) cochePolicia.SetActive(false);
        for (int i = 0; i < 2; i++)
        {
            if (policiasCalle != null && i < policiasCalle.Length && policiasCalle[i] != null)
                policiasCalle[i].gameObject.SetActive(false);
            if (barrerasCalle != null && i < barrerasCalle.Length && barrerasCalle[i] != null)
                barrerasCalle[i].SetActive(false);
            fasesPolicia[i] = 0;
        }
    }

    public void ReiniciarPolicias()
    {
        OcultarPolicias();
        ConfigurarPuntosPolicia(false);
    }

    public void IniciarPolicias()
    {
        if (!PoliciaDisponible()) return;

        OcultarPolicias();
        cochePolicia.SetActive(true);

        for (int i = 0; i < 2; i++)
        {
            /*
            if (salidasPolicia == null || salidasPolicia.Length <= i || salidasPolicia[i] == null ||
                modelosPolicia == null || modelosPolicia.Length <= i || modelosPolicia[i] == null)
            {
                Debug.LogWarning("Falta asignar la salida o el modelo del policía " + i, this);
                continue;
            }*/

            Transform policia = policiasCalle[i];
            NavMeshAgent agente = policia.GetComponent<NavMeshAgent>();

            /*
            if (agente == null)
            {
                Debug.LogWarning("El policía " + policia.name + " necesita un NavMeshAgent.", policia);
                continue;
            }*/

            // Posicionamos al policía antes de activarlo.
            policia.position = salidasPolicia[i].position;

            Vector3 escalaNormal = escalaPoliciaOriginal[i];

            modelosPolicia[i].localScale = new Vector3(escalaNormal.x, escalaNormal.y * escalaInicialPolicia, escalaNormal.z);

            policia.gameObject.SetActive(true);

            /*
            if (!agente.isOnNavMesh)
            {
                Debug.LogWarning("El policía " + policia.name + " no está sobre la NavMesh. Revisa su punto de salida.", policia);
                continue;
            }*/

            fasesPolicia[i] = 0;
            rutasPolicia[i] = StartCoroutine(MoverPolicia(i));
        }
    }

    private Vector3 DestinoPolicia(int indice, int fase)
    {
        Vector3 coche = cochePolicia.transform.position;
        float lado = indice == 0 ? -1f : 1f;
        float altura = coche.y + 1f;
        Transform barrera = barrerasCalle[indice].transform;
        float aceraX = barrera.position.x + Mathf.Abs(barrera.lossyScale.x) * 0.5f + 1.6f;
        switch (fase)
        {
            case 0: return coche + new Vector3(lado * 1.8f, 1f, 0.2f);
            case 1: return new Vector3(coche.x + lado * 1.8f, altura, coche.z - 3.3f);
            case 2: return new Vector3(aceraX, altura, coche.z - 3.3f);
            default: return new Vector3(aceraX, altura, barrera.position.z);
        }
    }

    private IEnumerator MoverPolicia(int indice)
    {
        // Permite que los objetivos terminen de restaurarse
        // antes de que un policía complete ninguno.
        yield return null;

        Transform policia = policiasCalle[indice];
        NavMeshAgent agente = policia.GetComponent<NavMeshAgent>();

        Transform[] ruta = indice == 0 ? rutaPoliciaDelante : rutaPoliciaDetras;

        if (agente == null || !agente.isActiveAndEnabled || !agente.isOnNavMesh)
        {
            //Debug.LogWarning("El policía no tiene un agente activo sobre la NavMesh.", policia);

            rutasPolicia[indice] = null;
            yield break;
        }

        if (ruta == null || ruta.Length != 2)
        {
            Debug.LogWarning("La ruta del policía debe tener dos puntos.", policia);

            rutasPolicia[indice] = null;
            yield break;
        }

        agente.isStopped = false;

        while (fasesPolicia[indice] < ruta.Length)
        {
            int fase = fasesPolicia[indice];
            Transform punto = ruta[fase];

            if (punto == null)
            {
                //Debug.LogWarning("Falta asignar el punto " + fase + " de la ruta del policía " + policia.name, policia);

                rutasPolicia[indice] = null;
                yield break;
            }

            if (!NavMesh.SamplePosition(punto.position, out NavMeshHit destino, 1f, agente.areaMask))
            {
                //Debug.LogWarning("El punto " + punto.name + " no está cerca de la NavMesh.", punto);

                rutasPolicia[indice] = null;
                yield break;
            }

            NavMeshPath camino = new NavMeshPath();

            if (!agente.CalculatePath(destino.position, camino) || camino.status != NavMeshPathStatus.PathComplete)
            {
                //Debug.LogWarning("El policía " + policia.name + " no puede llegar a " + punto.name, policia);

                rutasPolicia[indice] = null;
                yield break;
            }

            if (!agente.SetDestination(destino.position))
            {
                //Debug.LogWarning("No se ha podido iniciar la ruta del policía.", policia);

                rutasPolicia[indice] = null;
                yield break;
            }

            // Esperar a que Unity calcule la ruta.
            yield return null;

            while (agente.pathPending)
                yield return null;

            while (agente.isActiveAndEnabled && agente.isOnNavMesh && agente.pathStatus == NavMeshPathStatus.PathComplete &&
                   agente.remainingDistance > agente.stoppingDistance + 0.05f)
            {
                if (fase == 0 && modelosPolicia[indice] != null)
                {
                    float distanciaTotal = Vector3.Distance(salidasPolicia[indice].position, destino.position);

                    float distanciaRestante = Vector3.Distance(policia.position, destino.position);

                    float progreso = distanciaTotal > 0.01f ? 1f - Mathf.Clamp01(distanciaRestante / distanciaTotal) : 1f;

                    Vector3 escalaNormal = escalaPoliciaOriginal[indice];

                    modelosPolicia[indice].localScale = new Vector3(escalaNormal.x, escalaNormal.y * Mathf.Lerp(escalaInicialPolicia, 
                        1f, progreso), escalaNormal.z);
                }

                yield return null;
            }

            if (!agente.isActiveAndEnabled ||
                !agente.isOnNavMesh ||
                agente.pathStatus != NavMeshPathStatus.PathComplete)
            {
                Debug.LogWarning("El policía no ha podido completar su ruta.", policia);

                rutasPolicia[indice] = null;
                yield break;
            }

            modelosPolicia[indice].localScale = escalaPoliciaOriginal[indice];
            fasesPolicia[indice]++;
        }

        agente.ResetPath();

        barrerasCalle[indice].SetActive(true);
        rutasPolicia[indice] = null;

        ObjectiveTrigger objetivo = indice == 0 ? accesoSeguridadDelante : accesoSeguridadDetras;

        if (objetivo != null)
            objetivo.CompletarPorPolicia();
    }

    public void GuardarPolicias(MissionCheckpointState estado)
    {
        if (!PoliciaDisponible()) return;
        estado.cochePoliciaActivo = cochePolicia.activeSelf;
        estado.policiasActivos = new bool[2];
        estado.posicionesPolicias = new Vector3[2];
        estado.rotacionesPolicias = new Quaternion[2];
        estado.escalasPolicias = new Vector3[2];
        estado.barrerasActivas = new bool[2];
        estado.fasesPolicias = new int[2];
        for (int i = 0; i < 2; i++)
        {
            estado.policiasActivos[i] = policiasCalle[i].gameObject.activeSelf;
            estado.posicionesPolicias[i] = policiasCalle[i].position;
            estado.rotacionesPolicias[i] = policiasCalle[i].rotation;
            estado.escalasPolicias[i] = modelosPolicia[i].localScale;
            estado.barrerasActivas[i] = barrerasCalle[i].activeSelf;
            estado.fasesPolicias[i] = fasesPolicia[i];
        }
    }

    public void RestaurarPolicias(MissionCheckpointState estado)
    {
        if (!PoliciaDisponible() || estado.policiasActivos == null || estado.policiasActivos.Length < 2 ||
            estado.posicionesPolicias == null || estado.posicionesPolicias.Length < 2 ||
            estado.rotacionesPolicias == null || estado.rotacionesPolicias.Length < 2 ||
            estado.escalasPolicias == null || estado.escalasPolicias.Length < 2 ||
            estado.barrerasActivas == null || estado.barrerasActivas.Length < 2 ||
            estado.fasesPolicias == null || estado.fasesPolicias.Length < 2) 
            return;

        DetenerPolicias();
        cochePolicia.SetActive(estado.cochePoliciaActivo);
        for (int i = 0; i < 2; i++)
        {
            Transform policia = policiasCalle[i];
            NavMeshAgent agente = policia.GetComponent<NavMeshAgent>();

            policia.gameObject.SetActive(false);
            policia.position = estado.posicionesPolicias[i];
            policia.rotation = estado.rotacionesPolicias[i];

            modelosPolicia[i].localScale = estado.escalasPolicias[i];

            policia.gameObject.SetActive(estado.policiasActivos[i]);

            if (estado.policiasActivos[i] && agente != null)
            {
                if (!agente.isOnNavMesh || !agente.Warp(estado.posicionesPolicias[i]))
                {
                    Debug.LogWarning("No se ha podido restaurar al policía sobre la NavMesh.", policia);
                }

                policia.rotation = estado.rotacionesPolicias[i];
            }

            barrerasCalle[i].SetActive(estado.barrerasActivas[i]);
            fasesPolicia[i] = Mathf.Clamp(estado.fasesPolicias[i], 0, 2);
            if (manager.StepActualId == "step_seguretat_inicial" && manager.DecisionActualId == "d5_seguretat_completa" &&
                estado.policiasActivos[i] && !estado.barrerasActivas[i])
                rutasPolicia[i] = StartCoroutine(MoverPolicia(i));
        }
    }

    private void OnEnable()
    {
        if (manager == null) manager = GetComponent<MissionManager>();
        ReanudarPolicias();
    }

    private void OnDisable()
    {
        DetenerPolicias();
    }
    internal void PrepararObjetivosSeguridad(string decision)
    {
        if (manager.grupoSeguridad == null || accesoSeguridadDelante == null || accesoSeguridadDetras == null || manager.ordenSuministros == null) return;
        bool cerrarDetras = decision != "d5_balisat_davant";
        bool cortarSuministros = decision != "d5_gas_companyia";
        bool policia = decision == "d5_seguretat_completa" && PoliciaDisponible();
        ConfigurarPuntosPolicia(policia);
        var objetivos = new List<ObjectiveTrigger> { accesoSeguridadDelante };
        if (cerrarDetras) objetivos.Add(accesoSeguridadDetras);
        if (cortarSuministros) objetivos.Add(manager.ordenSuministros);
        manager.grupoSeguridad.PrepararDecision(decision, objetivos.ToArray());
        if (policia) IniciarPolicias();
        else OcultarPolicias();
        if (manager.bomberoSuministros != null) manager.bomberoSuministros.SetActive(cortarSuministros);
        if (manager.ordenSuministros.TryGetComponent(out DialogueTrigger dialogo)) dialogo.RestaurarUsado(false);
    }
}
