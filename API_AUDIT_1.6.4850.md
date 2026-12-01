# Historical RimWorld 1.6.4850 API audit

This document records the API audit performed against the old supplied `References/Assembly-CSharp.dll` for RimWorld 1.6.4850.

It is retained as historical project documentation only. It does **not** validate the current RimWorld 1.7 target. The current project resolves game references from the installed RimWorld 1.7 managed directory, and a fresh 1.7 API/build audit is required before release.

The 1.6 audit previously confirmed that the source avoided `Thing.AllComps` and `Thing.GetComp<T>()`, and used reflection for selected native members such as Deathrest binding, biosculpter nutrition storage, and power output. Those findings must not be assumed to hold for 1.7 without compiling and testing against the 1.7 assemblies.
