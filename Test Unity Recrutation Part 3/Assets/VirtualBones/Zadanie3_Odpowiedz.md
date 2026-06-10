# Zadanie 3 - VirtualBones

System jest zaimplementowany w `VirtualBonesSystem`.

## Cel

`VirtualBones` zarzadza wieloma szkieletami dla wlasnego renderowania skeletal meshy. Dane musza byc szybkie do przetwarzania i zwarte w pamieci.

## Model danych

System uzywa spakowanych tablic:

- `parentIndices` - indeks rodzica w ramach szkieletu, `-1` dla root bone,
- `localMatrices` - macierze kosci w parent space, zapisywane przez animacje,
- `worldMatrices` - macierze kosci w local-to-world, czytane przez rendering,
- tablice metadanych szkieletu: pierwszy bone, liczba bone'ow, root transform, dirty flag, generation.

Kazdy szkielet ma `VirtualSkeletonHandle`, czyli indeks + generacje. Dzieki temu po usunieciu i ponownym uzyciu slotu stary handle nie jest juz poprawny.

## Flow klatki

1. Gameplay moze dodac szkielet przez `AddSkeleton`.
2. Gameplay moze usunac szkielet przez `RemoveSkeleton`.
3. Gameplay moze przesunac szkielet w swiecie przez `MoveSkeleton`.
4. Animacje pobieraja `GetLocalTransforms(handle)` i wpisuja lokalne macierze kosci.
5. Rendering wywoluje `UpdateAllWorldMatrices()` albo `GetLocalToWorldMatrices(handle)`, a nastepnie przesyla wynik do skinningu.

## Dlaczego to jest wydajne

- Dane kosci sa w tablicach, wiec sa zwarte w pamieci i przyjazne dla cache CPU.
- Obliczanie local-to-world przechodzi liniowo po kosciach.
- Hierarchia wymaga, aby rodzic mial mniejszy indeks niz dziecko, wiec update nie potrzebuje rekursji ani stosu.
- Dirty flag sprawia, ze nieprzesuniete i nieanimowane szkielety nie musza byc przeliczane.
- Dodawanie zapisuje nowy szkielet na koncu spakowanego bufora.
- Usuwanie kompaktuje bufor kosci, zeby rendering nadal dostawal zwarte zakresy.
- `VirtualSkeletonHandle` z generacja chroni przed przypadkowym uzyciem stalego uchwytu.

## API

Gameplay:

```csharp
var system = new VirtualBonesSystem(maxSkeletons: 128, maxBones: 4096);
VirtualSkeletonHandle handle = system.AddSkeleton(parents, localMatrices, rootLocalToWorld);
system.MoveSkeleton(handle, newRootLocalToWorld);
system.RemoveSkeleton(handle);
```

Animacje:

```csharp
VirtualBoneLocalSlice locals = system.GetLocalTransforms(handle);
locals[boneIndex] = animatedParentSpaceMatrix;
```

Renderowanie:

```csharp
system.UpdateAllWorldMatrices();
VirtualBoneWorldSlice matrices = system.GetLocalToWorldMatrices(handle);
matrices.CopyTo(uploadBuffer);
```

## Kompromisy

Usuwanie wykonuje kompaktowanie tablic, wiec jest drozsze niz zwykly swap slotu szkieletu. W tym zadaniu jest to akceptowalny kompromis, poniewaz kluczowe sa szybkie, liniowe aktualizacje animacji/renderingu oraz zwarte dane. Jesli usuwanie byloby bardzo czeste, mozna rozbudowac system o allocator blokow albo deferred removal wykonywany na koncu klatki.
