using System.Collections;
using UnityEngine;

// Anima el rig del modelo de autoescala sin modificar el FBX ni sus materiales.
public sealed class AutoescalaDeployment : MonoBehaviour
{
    [SerializeField] private float duracionSalidaPatas = 1.4f;
    [SerializeField] private float duracionApoyoPatas = 0.7f;
    [SerializeField] private float duracionEscalera = 4f;
    [SerializeField] private float extensionLateralPatas = 1f;
    [SerializeField] private float inclinacionPatas = 25f;
    [SerializeField] private float extensionMaximaPorTramo = 8f;
    [SerializeField] private float alargamientoMaximo = 1.75f;

    private readonly Transform[] patas = new Transform[4];
    private readonly Transform[] apoyos = new Transform[4];
    private readonly Vector3[] posicionPatas = new Vector3[4];
    private readonly Vector3[] posicionApoyos = new Vector3[4];
    private readonly Vector3[] salidaPatas = new Vector3[4];
    private readonly Vector3[] bajadaApoyos = new Vector3[4];
    private readonly Quaternion[] rotacionPatas = new Quaternion[4];
    private readonly Quaternion[] rotacionFinalPatas = new Quaternion[4];
    private readonly Quaternion[] rotacionApoyos = new Quaternion[4];
    private readonly Quaternion[] orientacionApoyos = new Quaternion[4];
    private Transform torreta, tramoBase, tramoDos, tramoTres, cesta;
    private Renderer cestaVisual;
    private Quaternion rotacionTorreta, rotacionTramoBase, rotacionCesta;
    private Quaternion torretaFinal, tramoBaseFinal, cestaHorizontal;
    private Vector3 posicionTramoDos, posicionTramoTres, tramoDosFinal, tramoTresFinal;
    private Vector3 escalaTramoBase, escalaTramoBaseFinal, escalaCesta, escalaMundialCesta;
    private Coroutine animacion;
    private bool inicializado, rescateActivo;
    private float tiempo;
    private float DuracionTotal => Mathf.Max(0.01f, duracionSalidaPatas + duracionApoyoPatas + duracionEscalera);
    public float Progreso => inicializado && rescateActivo ? Mathf.Clamp01(tiempo / DuracionTotal) : 0f;
    public Renderer Cabina { get; private set; }

    public bool Inicializar(Transform modelo)
    {
        if (inicializado) return true;
        if (modelo == null) return false;
        Transform main = modelo.Find("camion escalera/Armature/main");
        if (main == null) { Debug.LogWarning("No se encuentra el rig de la autoescala nueva.", this); return false; }
        Transform cabina = main.Find("cabina.001");
        Cabina = cabina != null ? cabina.GetComponent<Renderer>() : null;
        torreta = main.Find("rot escalera");
        tramoBase = torreta != null ? torreta.Find("extensor 1") : null;
        tramoDos = tramoBase != null ? tramoBase.Find("extensor 2") : null;
        tramoTres = tramoDos != null ? tramoDos.Find("extensor 3") : null;
        cesta = tramoTres != null ? tramoTres.Find("sop cesta/base cesta") : null;
        Transform piezaCesta = cesta != null ? cesta.Find("cesta.001") : null;
        cestaVisual = piezaCesta != null ? piezaCesta.GetComponent<Renderer>() : null;
        string[] nombresPatas = { "pata ad", "pata ai", "pata dd", "pata di" };
        string[] nombresApoyos = { "Bone.019", "Bone.015", "Bone.017", "Bone.010" };
        if (Cabina == null || torreta == null || tramoBase == null || tramoDos == null || tramoTres == null || cestaVisual == null)
        {
            Debug.LogWarning("El modelo de autoescala no contiene todas las piezas necesarias.", this);
            return false;
        }
        for (int i = 0; i < patas.Length; i++)
        {
            patas[i] = main.Find(nombresPatas[i]);
            apoyos[i] = patas[i] != null ? patas[i].Find(nombresApoyos[i]) : null;
            if (apoyos[i] == null) { Debug.LogWarning("Falta un estabilizador de la autoescala.", this); return false; }
        }
        foreach (Animator animator in modelo.GetComponentsInChildren<Animator>(true)) animator.enabled = false;
        rotacionTorreta = torreta.localRotation;
        rotacionTramoBase = tramoBase.localRotation;
        rotacionCesta = cesta.localRotation;
        escalaTramoBase = tramoBase.localScale;
        escalaCesta = cesta.localScale;
        escalaMundialCesta = cesta.lossyScale;
        posicionTramoDos = tramoDos.localPosition;
        posicionTramoTres = tramoTres.localPosition;
        float sueloRuedas = float.PositiveInfinity;
        foreach (Renderer pieza in modelo.GetComponentsInChildren<Renderer>(true))
            if (pieza.name.ToLowerInvariant().StartsWith("rueda")) sueloRuedas = Mathf.Min(sueloRuedas, pieza.bounds.min.y);
        if (float.IsInfinity(sueloRuedas)) sueloRuedas = modelo.position.y;
        Vector3 lateral = Vector3.ProjectOnPlane(modelo.right, Vector3.up).normalized;
        for (int i = 0; i < patas.Length; i++)
        {
            posicionPatas[i] = patas[i].localPosition;
            posicionApoyos[i] = apoyos[i].localPosition;
            rotacionPatas[i] = patas[i].localRotation;
            rotacionApoyos[i] = apoyos[i].localRotation;
            orientacionApoyos[i] = apoyos[i].rotation;
            float lado = Vector3.Dot(apoyos[i].position - Cabina.bounds.center, lateral) >= 0f ? 1f : -1f;
            Vector3 direccionLateral = lateral * lado;
            salidaPatas[i] = patas[i].parent.InverseTransformVector(direccionLateral * extensionLateralPatas);

            // Medimos el apoyo con el brazo ya inclinado para que llegue al suelo sin atravesarlo.
            patas[i].localPosition = posicionPatas[i] + salidaPatas[i];
            Vector3 eje = Vector3.Cross(direccionLateral, Vector3.down).normalized;
            patas[i].rotation = Quaternion.AngleAxis(inclinacionPatas, eje) * patas[i].rotation;
            rotacionFinalPatas[i] = patas[i].localRotation;
            apoyos[i].rotation = orientacionApoyos[i];
            Renderer apoyoVisual = apoyos[i].GetComponentInChildren<Renderer>(true);
            float altura = apoyoVisual != null ? Mathf.Max(0f, apoyoVisual.bounds.min.y - sueloRuedas) : 0.5f;
            bajadaApoyos[i] = apoyos[i].parent.InverseTransformVector(Vector3.down * altura);
            patas[i].localPosition = posicionPatas[i];
            patas[i].localRotation = rotacionPatas[i];
            apoyos[i].localPosition = posicionApoyos[i];
            apoyos[i].localRotation = rotacionApoyos[i];
        }
        inicializado = true;
        return true;
    }

    public void Reiniciar()
    {
        if (animacion != null) StopCoroutine(animacion);
        animacion = null;
        rescateActivo = false;
        tiempo = 0f;
        if (!inicializado) return;
        for (int i = 0; i < patas.Length; i++)
        {
            patas[i].localPosition = posicionPatas[i];
            patas[i].localRotation = rotacionPatas[i];
            apoyos[i].localPosition = posicionApoyos[i];
            apoyos[i].localRotation = rotacionApoyos[i];
        }
        torreta.localRotation = rotacionTorreta;
        tramoBase.localRotation = rotacionTramoBase;
        tramoBase.localScale = escalaTramoBase;
        cesta.localScale = escalaCesta;
        tramoDos.localPosition = posicionTramoDos;
        tramoTres.localPosition = posicionTramoTres;
        cesta.localRotation = rotacionCesta;
    }

    public void ConfigurarRescate(bool activo, Transform ventana, Transform persona, float margen, bool restaurar = false, float progreso = 1f)
    {
        if (!inicializado) return;
        if (!activo) { if (rescateActivo) Reiniciar(); return; }
        if (rescateActivo && !restaurar) return;
        Reiniciar();
        rescateActivo = true;
        CalcularPosicionFinal(ventana, persona, margen);
        tiempo = restaurar ? Mathf.Clamp01(progreso) * DuracionTotal : 0f;
        AplicarPose(tiempo);
        if (tiempo < DuracionTotal && isActiveAndEnabled) animacion = StartCoroutine(Desplegar());
    }

    private void CalcularPosicionFinal(Transform ventana, Transform persona, float margen)
    {
        cestaHorizontal = cesta.rotation;
        if (ventana == null || persona == null)
        {
            torretaFinal = rotacionTorreta;
            tramoBaseFinal = rotacionTramoBase;
            escalaTramoBaseFinal = escalaTramoBase;
            tramoDosFinal = posicionTramoDos;
            tramoTresFinal = posicionTramoTres;
            return;
        }
        float lado = transform.position.x >= ventana.position.x ? 1f : -1f;
        Vector3 objetivo = new Vector3(ventana.position.x + lado * (cestaVisual.bounds.extents.x + Mathf.Max(0f, margen)),
            persona.position.y, ventana.position.z);
        Vector3 inicial = cestaVisual.bounds.center - tramoBase.position;
        Vector3 destino = objetivo - tramoBase.position;
        Vector3 horizontalInicial = Vector3.ProjectOnPlane(inicial, Vector3.up);
        Vector3 horizontalDestino = Vector3.ProjectOnPlane(destino, Vector3.up);
        float angulo = horizontalInicial.sqrMagnitude > 0.0001f && horizontalDestino.sqrMagnitude > 0.0001f
            ? Vector3.SignedAngle(horizontalInicial, horizontalDestino, Vector3.up) : 0f;
        torreta.rotation = Quaternion.AngleAxis(angulo, Vector3.up) * torreta.rotation;
        float longitudInicial = (cestaVisual.bounds.center - tramoBase.position).magnitude;
        float longitudNecesaria = (objetivo - tramoBase.position).magnitude;
        float factor = Mathf.Clamp(longitudNecesaria / Mathf.Max(0.01f, longitudInicial + extensionMaximaPorTramo * 2f), 1f, alargamientoMaximo);
        escalaTramoBaseFinal = Vector3.Scale(escalaTramoBase, new Vector3(1f, factor, 1f));
        tramoBase.localScale = escalaTramoBaseFinal;
        for (int i = 0; i < 4; i++)
        {
            cesta.rotation = cestaHorizontal;
            CompensarEscalaCesta();
            Vector3 direccionActual = cestaVisual.bounds.center - tramoBase.position;
            Vector3 direccionObjetivo = objetivo - tramoBase.position;
            if (direccionActual.sqrMagnitude < 0.0001f || direccionObjetivo.sqrMagnitude < 0.0001f) break;
            tramoBase.rotation = Quaternion.FromToRotation(direccionActual, direccionObjetivo) * tramoBase.rotation;
        }
        cesta.rotation = cestaHorizontal;
        CompensarEscalaCesta();
        Vector3 eje = (cestaVisual.bounds.center - tramoBase.position).normalized;
        float extension = Mathf.Clamp(Vector3.Dot(objetivo - cestaVisual.bounds.center, eje), 0f, extensionMaximaPorTramo * 2f * factor);
        tramoDos.localPosition = posicionTramoDos + tramoDos.parent.InverseTransformVector(eje * (extension * 0.5f));
        tramoTres.localPosition = posicionTramoTres + tramoTres.parent.InverseTransformVector(eje * (extension * 0.5f));
        torretaFinal = torreta.localRotation;
        tramoBaseFinal = tramoBase.localRotation;
        tramoDosFinal = tramoDos.localPosition;
        tramoTresFinal = tramoTres.localPosition;
        torreta.localRotation = rotacionTorreta;
        tramoBase.localRotation = rotacionTramoBase;
        tramoBase.localScale = escalaTramoBase;
        cesta.localScale = escalaCesta;
        tramoDos.localPosition = posicionTramoDos;
        tramoTres.localPosition = posicionTramoTres;
        cesta.localRotation = rotacionCesta;
    }

    private void CompensarEscalaCesta()
    {
        cesta.localScale = escalaCesta;
        Vector3 actual = cesta.lossyScale;
        if (Mathf.Abs(actual.x) > 0.0001f && Mathf.Abs(actual.y) > 0.0001f && Mathf.Abs(actual.z) > 0.0001f)
            cesta.localScale = Vector3.Scale(escalaCesta, new Vector3(escalaMundialCesta.x / actual.x, escalaMundialCesta.y / actual.y, escalaMundialCesta.z / actual.z));
    }

    private IEnumerator Desplegar()
    {
        while (tiempo < DuracionTotal)
        {
            yield return null;
            tiempo = Mathf.Min(DuracionTotal, tiempo + Time.deltaTime);
            AplicarPose(tiempo);
        }
        animacion = null;
    }

    private static float Suave(float valor) { valor = Mathf.Clamp01(valor); return valor * valor * (3f - 2f * valor); }
    private void AplicarPose(float transcurrido)
    {
        float lateral = Suave(transcurrido / Mathf.Max(0.01f, duracionSalidaPatas));
        float apoyo = Suave((transcurrido - duracionSalidaPatas) / Mathf.Max(0.01f, duracionApoyoPatas));
        float giro = Suave((transcurrido - duracionSalidaPatas - duracionApoyoPatas) / Mathf.Max(0.01f, duracionEscalera * 0.55f));
        float extension = Suave((transcurrido - duracionSalidaPatas - duracionApoyoPatas - duracionEscalera * 0.35f) / Mathf.Max(0.01f, duracionEscalera * 0.65f));
        for (int i = 0; i < patas.Length; i++)
        {
            patas[i].localPosition = posicionPatas[i] + salidaPatas[i] * lateral;
            patas[i].localRotation = Quaternion.Slerp(rotacionPatas[i], rotacionFinalPatas[i], apoyo);
            apoyos[i].rotation = orientacionApoyos[i];
            apoyos[i].localPosition = posicionApoyos[i] + bajadaApoyos[i] * apoyo;
        }
        torreta.localRotation = Quaternion.Slerp(rotacionTorreta, torretaFinal, giro);
        tramoBase.localRotation = Quaternion.Slerp(rotacionTramoBase, tramoBaseFinal, giro);
        tramoBase.localScale = Vector3.Lerp(escalaTramoBase, escalaTramoBaseFinal, extension);
        tramoDos.localPosition = Vector3.Lerp(posicionTramoDos, tramoDosFinal, extension);
        tramoTres.localPosition = Vector3.Lerp(posicionTramoTres, tramoTresFinal, extension);
        if (giro > 0f) { cesta.rotation = cestaHorizontal; CompensarEscalaCesta(); }
        else { cesta.localRotation = rotacionCesta; cesta.localScale = escalaCesta; }
    }
}
