# Decision 0001: engine

**Date:** 29 December 2026  
**Status:** accepted, see [decision 0002](0002-owner-approvals.md)

## Comparison

| Question | Unity 6.7 LTS | Unreal Engine 5 | Godot 4 |
|---|---|---|---|
| Runs well on this laptop (16 GB memory, 6 GB graphics) | Expected to, with URP | Below Epic's recommended 32 GB and 8 GB | Yes, lightest |
| Disk space | Moderate | Largest. One third-party guide says over 100 GB for a full setup. | Very small |
| Language | C#, taught in many degree courses | C++ and Blueprints | GDScript or C# |
| Co-op tools | Official networking, lobby and relay | Very strong built-in networking, services added separately | Basic built-in networking, services are up to us |
| Cinematics | Timeline and Cinemachine | Best of the three | Basic |
| Visual ceiling | High enough for our style | Highest | Lower |
| Sinhala and Tamil text | New shaping engine, must be tested | Must be tested | Must be tested |
| Cost | Personal plan is free up to $200,000 yearly revenue and funding | Check current terms before choosing | Free, open source |
| Asset store and learning material | Very large | Very large | Smaller |

Statements about Godot, Unreal's networking and general strengths are engineering judgement. They were not researched for this document.

## Recommendation

**Unity 6.7 LTS.** It fits the laptop, C# suits a software engineering student, and it covers co-op and cinematics without building everything ourselves.

Unreal would give better visuals sooner, but slow compiles and memory limits on this laptop would cost time every day.

## Known concerns

- 6.7 LTS is new. It was released on 9 December 2026. If a serious bug appears, 6.3 LTS is supported until December 2027, but its text engine is older.
- Text shaping must pass its test in the first week of Phase 2.
- Unity has changed its prices before. Keeping rules in plain C# and content in JSON limits the cost of leaving.

## Sources

- [Unity 6.7 LTS announcement](https://unity.com/blog/unity-6.7-lts-is-now-available)
- [Unity 6 support dates](https://unity.com/releases/unity-6/support)
- [Unity plan thresholds](https://web-prd.hexagon.unity.com/products/pricing-updates)
- [Text generator features](https://docs.unity3d.com/Packages/com.unity.ugui@7.1/manual/TextMeshPro/AdvancedTextGeneratorFeatures.html)
- [Advanced Text Generator discussion](https://discussions.unity.com/t/advanced-text-generator-in-textmesh-pro/1744544)
- [Netcode for GameObjects](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@2.8/manual/index.html)
- [Unreal hardware recommendations](https://dev.epicgames.com/documentation/unreal-engine/hardware-and-software-specifications-for-unreal-engine)
- [Unreal disk space, third-party](https://www.techspot.com/downloads/6697-unreal-engine.html)

These were read as search summaries. Check the Unity plan terms yourself before accepting them.
