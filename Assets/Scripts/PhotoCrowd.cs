using System.Collections.Generic;
using UnityEngine;

namespace FlappyBird
{
  /// <summary>
  /// Grupka widzów stojących za polem gry (na trawie), którzy robią ptakowi zdjęcia:
  /// patrzą na ptaka, unoszą aparaty i co chwilę błyskają fleszem. Jadą ze światem jak reszta podłoża.
  /// Pojawiają się co 15 minięty słupków.
  /// </summary>
  public sealed class PhotoCrowd : MonoBehaviour
  {
    private const float SpawnX = 13f;
    private const float DespawnX = -13f;
    private const float StandZ = 1.7f;

    private sealed class Person
    {
      public Transform Root;
      public GameObject Flash;
      public float NextFlash;
      public float FlashOff;
    }

    private sealed class Group
    {
      public Transform Root;
      public readonly List<Person> People = new();
    }

    private static readonly Color[] Shirts =
    {
      new(0.85f, 0.25f, 0.25f), new(0.25f, 0.5f, 0.85f), new(0.95f, 0.75f, 0.2f),
      new(0.35f, 0.7f, 0.4f), new(0.7f, 0.4f, 0.8f), new(0.95f, 0.55f, 0.2f),
    };

    private static readonly Color[] Skins =
    {
      new(0.96f, 0.78f, 0.64f), new(0.84f, 0.62f, 0.45f), new(0.62f, 0.42f, 0.3f), new(0.98f, 0.84f, 0.72f),
    };

    private readonly List<Group> _groups = new();
    private Material _flashMaterial;
    private Material _pants;
    private Material _dark;
    private Material _lens;

    public static PhotoCrowd Create()
    {
      var go = new GameObject("PhotoCrowd");
      var crowd = go.AddComponent<PhotoCrowd>();
      crowd._flashMaterial = ArtLibrary.Unlit(new Color(1f, 1f, 0.9f, 1f));
      crowd._pants = ArtLibrary.StylizedFixed(new Color(0.22f, 0.25f, 0.38f), null, 0.2f);
      crowd._dark = ArtLibrary.StylizedFixed(new Color(0.1f, 0.1f, 0.12f), null, 0.3f);
      crowd._lens = ArtLibrary.StylizedFixed(new Color(0.45f, 0.6f, 0.75f), null, 0.6f);
      return crowd;
    }

    public void Clear()
    {
      foreach (var group in _groups)
      {
        if (group.Root != null)
        {
          Destroy(group.Root.gameObject);
        }
      }

      _groups.Clear();
    }

    /// <summary>Dodaje 2–3 osoby wjeżdżące z prawej strony.</summary>
    public void SpawnGroup()
    {
      var group = new Group { Root = new GameObject("Group").transform };
      group.Root.SetParent(transform, false);
      group.Root.position = new Vector3(SpawnX, GameWorld.GroundTopY, StandZ);
      var count = Random.Range(2, 4);
      for (var i = 0; i < count; i++)
      {
        var person = BuildPerson(group.Root, new Vector3((i * 1.05f) + Random.Range(-0.15f, 0.15f), 0f, Random.Range(-0.35f, 0.35f)), i);
        person.NextFlash = Time.time + Random.Range(0.2f, 1.6f);
        group.People.Add(person);
      }

      _groups.Add(group);
    }

    private Person BuildPerson(Transform parent, Vector3 offset, int index)
    {
      var shirt = ArtLibrary.StylizedFixed(Shirts[Random.Range(0, Shirts.Length)], null, 0.3f);
      var skin = ArtLibrary.StylizedFixed(Skins[Random.Range(0, Skins.Length)], null, 0.3f);
      var root = new GameObject("Person").transform;
      root.SetParent(parent, false);
      root.localPosition = offset;
      root.localScale = Vector3.one * Random.Range(1.15f, 1.4f);

      foreach (var side in new[] { -1f, 1f })
      {
        Part(PrimitiveType.Cylinder, root, _pants, new Vector3(side * 0.075f, 0.2f, 0f), new Vector3(0.12f, 0.2f, 0.12f));
      }

      Part(PrimitiveType.Cylinder, root, shirt, new Vector3(0f, 0.55f, 0f), new Vector3(0.3f, 0.17f, 0.2f));
      Part(PrimitiveType.Sphere, root, skin, new Vector3(0f, 0.93f, 0f), Vector3.one * 0.3f);
      Part(PrimitiveType.Sphere, root, _dark, new Vector3(0f, 1.02f, -0.015f), new Vector3(0.32f, 0.16f, 0.32f)); // włosy / czapka
      Part(PrimitiveType.Sphere, root, _dark, new Vector3(-0.065f, 0.95f, 0.125f), Vector3.one * 0.04f);
      Part(PrimitiveType.Sphere, root, _dark, new Vector3(0.065f, 0.95f, 0.125f), Vector3.one * 0.04f);

      // Aparat przy twarzy, trzymany oburącz.
      var cameraPos = new Vector3(0f, 0.93f, 0.28f);
      Part(PrimitiveType.Cube, root, _dark, cameraPos, new Vector3(0.2f, 0.12f, 0.07f));
      Part(PrimitiveType.Cylinder, root, _lens, cameraPos + new Vector3(0f, 0f, 0.05f), new Vector3(0.07f, 0.02f, 0.07f), Quaternion.Euler(90f, 0f, 0f));
      foreach (var side in new[] { -1f, 1f })
      {
        Arm(root, skin, new Vector3(side * 0.17f, 0.64f, 0f), cameraPos + new Vector3(side * 0.08f, -0.02f, 0f));
      }

      var flash = ArtLibrary.CreatePrimitive(PrimitiveType.Sphere, "Flash", root, _flashMaterial);
      flash.transform.localPosition = cameraPos + new Vector3(0f, 0.08f, 0.1f);
      flash.transform.localScale = Vector3.one * 0.28f;
      flash.SetActive(false);

      return new Person { Root = root, Flash = flash };
    }

    private static void Part(PrimitiveType type, Transform parent, Material material, Vector3 position, Vector3 scale, Quaternion? rotation = null)
    {
      var part = ArtLibrary.CreatePrimitive(type, type.ToString(), parent, material);
      part.transform.localPosition = position;
      part.transform.localRotation = rotation ?? Quaternion.identity;
      part.transform.localScale = scale;
    }

    private static void Arm(Transform parent, Material material, Vector3 from, Vector3 to)
    {
      var arm = ArtLibrary.CreatePrimitive(PrimitiveType.Cylinder, "Arm", parent, material);
      var delta = to - from;
      arm.transform.localPosition = (from + to) * 0.5f;
      arm.transform.localRotation = Quaternion.FromToRotation(Vector3.up, delta.normalized);
      arm.transform.localScale = new Vector3(0.07f, delta.magnitude * 0.5f, 0.07f);
    }

    private void Update()
    {
      var manager = GameManager.Instance;
      if (manager == null)
      {
        return;
      }

      var moving = manager.IsWorldMoving;
      var dx = moving ? GameWorld.ScrollSpeed * Time.deltaTime : 0f;
      var birdPosition = manager.Bird != null ? manager.Bird.transform.position : Vector3.zero;

      for (var g = _groups.Count - 1; g >= 0; g--)
      {
        var group = _groups[g];
        group.Root.position += Vector3.left * dx;
        if (group.Root.position.x < DespawnX)
        {
          Destroy(group.Root.gameObject);
          _groups.RemoveAt(g);
          continue;
        }

        foreach (var person in group.People)
        {
          // Patrzą na ptaka (obrót tylko wokół osi Y).
          var look = birdPosition - person.Root.position;
          look.y = 0f;
          if (look.sqrMagnitude > 0.01f)
          {
            person.Root.rotation = Quaternion.Slerp(person.Root.rotation, Quaternion.LookRotation(look.normalized), Time.deltaTime * 6f);
          }

          // Flesz: tylko gdy ptak jest w pobliżu i gra trwa.
          var near = Mathf.Abs(person.Root.position.x - birdPosition.x) < 9f && manager.IsPlaying;
          if (person.Flash.activeSelf && Time.time >= person.FlashOff)
          {
            person.Flash.SetActive(false);
          }

          if (near && Time.time >= person.NextFlash)
          {
            person.Flash.SetActive(true);
            person.FlashOff = Time.time + 0.12f;
            person.NextFlash = Time.time + Random.Range(0.7f, 1.9f);
          }
        }
      }
    }
  }
}
