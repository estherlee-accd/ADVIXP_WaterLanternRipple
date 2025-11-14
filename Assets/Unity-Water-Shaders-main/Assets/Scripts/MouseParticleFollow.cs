using UnityEngine;

public class MouseParticleFollow : MonoBehaviour
{
    public Camera mainCam;
    public ParticleSystem rippleParticles;
    public LayerMask waterLayer;
    public Transform waterPlane; // assign your scaled water plane here

    private ParticleSystem.EmissionModule emission;

    void Start()
    {
        if (mainCam == null) mainCam = Camera.main;
        emission = rippleParticles.emission;
        emission.enabled = false; // start off
    }

    void Update()
    {
        Ray ray = mainCam.ScreenPointToRay(Input.mousePosition);

        if (Physics.Raycast(ray, out RaycastHit hit, Mathf.Infinity, waterLayer))
        {
            // Convert hit point to local space of scaled plane
            Vector3 localPos = waterPlane.InverseTransformPoint(hit.point);

            // Map to UV coordinates (0-1)
            Vector2 uv = new Vector2(
                localPos.x / waterPlane.localScale.x + 0.5f,
                localPos.z / waterPlane.localScale.z + 0.5f
            );

            // Optional: pass UV to shader if needed
            Shader.SetGlobalVector("_MouseRippleUV", new Vector4(uv.x, uv.y, 0, 0));

            // Smoothly move particle system to hit position
            Vector3 targetPos = hit.point + Vector3.up * 0.05f;
            rippleParticles.transform.position = Vector3.Lerp(
                rippleParticles.transform.position,
                targetPos,
                Time.deltaTime * 20f
            );

            // Emit while left mouse button is held
            if (Input.GetMouseButton(0))
            {
                emission.enabled = true;
                if (!rippleParticles.isPlaying) rippleParticles.Play();
            }
            else
            {
                emission.enabled = false;
            }
        }
        else
        {
            emission.enabled = false;
        }
    }
}
