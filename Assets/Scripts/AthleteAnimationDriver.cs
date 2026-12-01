using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace JustSmash
{
    // Additive in-place recovery tracks. Time zero is the committed hit, not the start of a windup.
    // Racket arm, spine, contact probe and gameplay root are deliberately not channels in this slice.
    internal sealed class AthleteAnimationDriver
    {
        internal struct Pose
        {
            internal float heel, toeYaw, kneeYaw, gazeYaw;
            internal Vector3 freeWrist;
        }
        struct Key { internal float time; internal Pose pose; }
        static readonly string[] Families = { "Clear", "Drop", "Smash", "Backhand" };
        readonly Key[][] tracks = new Key[4][];
        static AthleteAnimationDriver shared;
        internal static AthleteAnimationDriver Load()
        {
            if (shared != null) return shared;
            var source = Resources.Load<TextAsset>("OverheadRecovery");
            if (!source) throw new InvalidOperationException("Missing OverheadRecovery.csv");
            return shared = new AthleteAnimationDriver(source.text);
        }

        internal AthleteAnimationDriver(string source)
        {
            var byClip = Array.ConvertAll(Families, _ => new List<Key>());
            using var reader = new StringReader(source);
            if (reader.ReadLine() != "clip,time_s,heel_deg,toe_yaw_deg,knee_yaw_deg,free_x_m,free_y_m,free_z_m,gaze_yaw_deg")
                throw new FormatException("Incorrect OverheadRecovery channels");
            for (string line; (line = reader.ReadLine()) != null;)
            {
                var s = line.Split(','); int index = Array.IndexOf(Families, s[0]);
                if (s.Length != 9 || index < 0) throw new FormatException("Unknown overhead key: " + line);
                float Read(int col, float min, float max)
                {
                    float v = float.Parse(s[col], NumberStyles.Float, CultureInfo.InvariantCulture);
                    if (!float.IsFinite(v) || v < min || v > max) throw new FormatException("Overhead key out of range: " + line);
                    return v;
                }
                var keys = byClip[index]; float time = Read(1, 0, .65f);
                if (keys.Count != 0 && time <= keys[keys.Count - 1].time) throw new FormatException("Unordered overhead keys: " + line);
                keys.Add(new Key { time = time, pose = new Pose { heel = Read(2, 0, 35), toeYaw = Read(3, -45, 45), kneeYaw = Read(4, -45, 45),
                    freeWrist = new Vector3(Read(5, -.18f, .18f), Read(6, -.18f, .18f), Read(7, -.18f, .18f)), gazeYaw = Read(8, -30, 30) } });
            }
            for (int i = 0; i < tracks.Length; ++i)
            {
                var keys = byClip[i];
                if (keys.Count < 3 || keys[0].time != 0 || keys[keys.Count - 1].time != .65f || !Neutral(keys[0].pose) || !Neutral(keys[keys.Count - 1].pose))
                    throw new FormatException("Impact and exit of " + Families[i] + " must be neutral");
                tracks[i] = keys.ToArray();
            }
        }
        static bool Neutral(Pose p) => p.heel == 0 && p.toeYaw == 0 && p.kneeYaw == 0 && p.gazeYaw == 0 && p.freeWrist.sqrMagnitude == 0;

        internal Pose Sample(string stroke, bool backhand, float elapsed)
        {
            int track = stroke == "Clear" ? 0 : stroke == "Drop" ? 1 : stroke == "Smash" ? 2 : -1;
            if (track < 0 || !(elapsed > 0 && elapsed < .65f)) return default;
            var keys = tracks[backhand ? 3 : track];
            int i = 1; while (keys[i].time < elapsed) ++i;
            Key a = keys[i - 1], b = keys[i]; float u = (elapsed - a.time) / (b.time - a.time);
            u = u * u * (3 - 2 * u); // C1 at the authored accents; no frame delta or previous pose.
            return new Pose { heel = a.pose.heel + (b.pose.heel - a.pose.heel) * u, toeYaw = a.pose.toeYaw + (b.pose.toeYaw - a.pose.toeYaw) * u,
                kneeYaw = a.pose.kneeYaw + (b.pose.kneeYaw - a.pose.kneeYaw) * u, gazeYaw = a.pose.gazeYaw + (b.pose.gazeYaw - a.pose.gazeYaw) * u,
                freeWrist = Vector3.LerpUnclamped(a.pose.freeWrist, b.pose.freeWrist, u) };
        }
    }
}
