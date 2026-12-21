using System.Collections.Generic;
using UnityEngine;

namespace Zak
{
    /// <summary>Caractéristiques de vol d'un avion (reprises du prototype navigateur).</summary>
    [System.Serializable]
    public struct PlaneStats
    {
        public string name;
        public float vt;     // vitesse de croisière (m/s)
        public float glide;  // finesse : plus c'est haut, plus il plane loin
        public float turn;   // facilité à tourner
        public float eff;    // stabilité 0..1 (en dessous de 1, il tangue)

        public static PlaneStats Classique => new PlaneStats { name = "Classique", vt = 6f, glide = 4.5f, turn = 1.1f, eff = 0.85f };
    }

    /// <summary>État de l'avion. Repère Unity : x à droite, y en haut, z vers l'avant.</summary>
    public struct FlightState
    {
        public Vector3 pos;
        public float v;      // vitesse
        public float gam;    // pente (radians, positif = nez en haut)
        public float psi;    // cap (radians, 0 = +z, positif = vers la droite)
        public float phi;    // inclinaison (radians)
        public float t;      // temps de vol
        public float pitch;  // commande de tangage -1..1 (positif = cabrer)
        public float thrust; // poussée en plus (bonus)
        public float dragMul;

        public Vector3 Forward => new Vector3(Mathf.Sin(psi), 0f, Mathf.Cos(psi));
    }

    /// <summary>Colonne d'air chaud qui fait monter l'avion.</summary>
    public struct Thermal
    {
        public float x, z, r, up;
    }

    public static class FlightPhysics
    {
        public const float G = 9.81f;
        public const float LaunchHeight = 1.7f;

        /// <summary>La colline de départ (même forme que dans le prototype).</summary>
        public static float Ground(float x, float z) => 3f * Mathf.Exp(-(x * x + z * z) / 40f);

        /// <summary>Vitesse de départ et pente selon la puissance du lancer (0..1).</summary>
        public static void Launch(ref FlightState s, float power, float yaw)
        {
            s.v = 4f + 12f * power;
            s.t = 0f;
            s.psi = yaw;
            s.gam = 0.12f + power * 0.2f;
            s.phi = 0f;
            s.dragMul = 1f;
        }

        /// <summary>Un pas de simulation. steer : -1 (gauche) .. 1 (droite).</summary>
        public static void Step(ref FlightState s, in PlaneStats p, Vector3 wind, IList<Thermal> thermals, float dt, float steer)
        {
            float D = G / (p.glide * p.vt * p.vt);
            s.t += dt;
            s.gam += (1f - p.eff) * 1.4f * Mathf.Sin(s.t * 5.5f) * dt;

            float phiT = steer * 0.65f;
            s.gam += s.pitch * 0.9f * dt * Mathf.Min(1f, s.v / 5f);
            s.phi += (phiT - s.phi) * Mathf.Min(1f, dt * 4f);

            float lift = G * (1f + 1.5f * (s.v / p.vt - 1f));
            if (s.v < p.vt * 0.55f) lift *= s.v / (p.vt * 0.55f);
            lift = Mathf.Max(0f, lift);

            float drag = D * s.v * s.v * (1f + Mathf.Abs(s.phi) * 0.4f);
            float dragMul = s.dragMul <= 0f ? 1f : s.dragMul;
            s.v += (-G * Mathf.Sin(s.gam) - drag * dragMul + s.thrust) * dt;
            s.v = Mathf.Max(0.5f, s.v);

            s.gam += ((lift * Mathf.Cos(s.phi) - G * Mathf.Cos(s.gam)) / Mathf.Max(s.v, 1.5f)) * dt;
            s.gam = Mathf.Clamp(s.gam, -1.35f, 1.1f);
            s.psi += G * Mathf.Tan(s.phi) / Mathf.Max(s.v, 2f) * p.turn * dt;

            float up = 0f;
            if (thermals != null)
            {
                for (int i = 0; i < thermals.Count; i++)
                {
                    var th = thermals[i];
                    float d = Mathf.Sqrt((s.pos.x - th.x) * (s.pos.x - th.x) + (s.pos.z - th.z) * (s.pos.z - th.z));
                    if (d < th.r) up += th.up * (1f - (d / th.r) * (d / th.r));
                }
            }

            float cg = Mathf.Cos(s.gam);
            s.pos.x += (s.v * Mathf.Sin(s.psi) * cg + wind.x) * dt;
            s.pos.z += (s.v * Mathf.Cos(s.psi) * cg + wind.z) * dt;
            s.pos.y += (s.v * Mathf.Sin(s.gam) + up) * dt;
        }
    }
}
