using System;
using UnityEngine;

namespace EchoesNorth.Gameplay
{
    /// <summary>Fills a wide landscape with copies of one model. Only the places are saved, which keeps the scene small.</summary>
    public sealed class ManyCopies : MonoBehaviour
    {
        public GameObject model = null!;
        [Tooltip("x and z of the place, then the turn in degrees, then the size.")]
        public Vector4[] places = Array.Empty<Vector4>();

        private void Awake()
        {
            foreach (var p in places)
            {
                var copy = Instantiate(model, new Vector3(p.x, model.transform.position.y, p.y), Quaternion.Euler(0, p.z, 0), transform);
                copy.transform.localScale = Vector3.one * p.w;
                copy.SetActive(true);
            }
        }
    }
}
