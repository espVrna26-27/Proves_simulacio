using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PoliceManager : MonoBehaviour
{
    private MissionManager manager;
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
        for (int i = 0; i < escalaPoliciaOriginal.Length; i++)
            if (policiasCalle != null && i < policiasCalle.Length && policiasCalle[i] != null)
                escalaPoliciaOriginal[i] = policiasCalle[i].localScale;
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
               policiasCalle[0] != null && policiasCalle[1] != null && barrerasCalle[0] != null && barrerasCalle[1] != null;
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
            if (rutasPolicia[i] != null) StopCoroutine(rutasPolicia[i]);
            rutasPolicia[i] = null;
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
            float lado = i == 0 ? -1f : 1f;
            policiasCalle[i].position = cochePolicia.transform.position + new Vector3(lado * 0.45f, 0.70f, 0f);
            Vector3 escala = escalaPoliciaOriginal[i];
            policiasCalle[i].localScale = new Vector3(escala.x, escala.y * 0.45f, escala.z);
            policiasCalle[i].gameObject.SetActive(true);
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
        // El primer frame permite restaurar los objetivos antes de completar ninguno.
        yield return null;
        Transform policia = policiasCalle[indice];
        while (fasesPolicia[indice] < 4)
        {
            int fase = fasesPolicia[indice];
            Vector3 destino = DestinoPolicia(indice, fase);
            Vector3 posicion = policia.position;
            if (fase != 0) posicion.y = destino.y;
            Vector3 direccion = destino - posicion;
            Vector3 horizontal = Vector3.ProjectOnPlane(direccion, Vector3.up);
            if (horizontal.sqrMagnitude > 0.0001f) policia.rotation = Quaternion.LookRotation(horizontal, Vector3.up);
            posicion = Vector3.MoveTowards(posicion, destino, Mathf.Max(0.1f, velocidadPolicia) * Time.deltaTime);
            if (fase == 0)
            {
                float distancia = Mathf.Abs(posicion.x - cochePolicia.transform.position.x);
                float progreso = Mathf.InverseLerp(0.45f, 1.8f, distancia);
                Vector3 escala = escalaPoliciaOriginal[indice];
                policia.localScale = new Vector3(escala.x, escala.y * Mathf.Lerp(0.45f, 1f, progreso), escala.z);
            }
            else if ((posicion - destino).sqrMagnitude > 0.01f)
                posicion.y += Mathf.Abs(Mathf.Sin(Time.time * 12f)) * 0.08f;
            policia.position = posicion;
            if ((new Vector2(posicion.x, posicion.z) - new Vector2(destino.x, destino.z)).sqrMagnitude < 0.0025f &&
                (fase != 0 || Mathf.Abs(posicion.y - destino.y) < 0.05f))
            {
                policia.position = destino;
                policia.localScale = escalaPoliciaOriginal[indice];
                fasesPolicia[indice]++;
            }
            yield return null;
        }
        policia.position = DestinoPolicia(indice, 3);
        barrerasCalle[indice].SetActive(true);
        rutasPolicia[indice] = null;
        ObjectiveTrigger objetivo = indice == 0 ? accesoSeguridadDelante : accesoSeguridadDetras;
        if (objetivo != null) objetivo.CompletarPorPolicia();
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
            estado.escalasPolicias[i] = policiasCalle[i].localScale;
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
            estado.fasesPolicias == null || estado.fasesPolicias.Length < 2) return;
        DetenerPolicias();
        cochePolicia.SetActive(estado.cochePoliciaActivo);
        for (int i = 0; i < 2; i++)
        {
            policiasCalle[i].position = estado.posicionesPolicias[i];
            policiasCalle[i].rotation = estado.rotacionesPolicias[i];
            policiasCalle[i].localScale = estado.escalasPolicias[i];
            policiasCalle[i].gameObject.SetActive(estado.policiasActivos[i]);
            barrerasCalle[i].SetActive(estado.barrerasActivas[i]);
            fasesPolicia[i] = Mathf.Clamp(estado.fasesPolicias[i], 0, 4);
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
