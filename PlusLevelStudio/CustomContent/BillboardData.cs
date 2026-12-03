using HarmonyLib;
using MTM101BaldAPI;
using MTM101BaldAPI.AssetTools;
using Newtonsoft.Json;
using PlusStudioLevelFormat;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PlusLevelStudio.CustomContent
{
    [Serializable]
    public class BillboardData
    {
        [JsonIgnore]
        public static Material spriteMaterial;
        [JsonIgnore]
        public static Material inWorldMaterial;

        public string sprite;
        public string offSprite;

        public float[] pivot = new float[] { 0.5f, 0.5f };
        public float pixelsPerUnit = 50f;
        public bool billboarded = false;
        public float billboardHitboxRadius = 1f;
        public bool solid = false;
        public bool doubleSided = true;
        public float height = 0f;

        [JsonIgnore]
        const byte version = 0;

        [JsonIgnore]
        public Texture2D texture;
        [JsonIgnore]
        public Texture2D offTexture;
        [JsonIgnore]
        public Texture2D textureLightGuide;
        [JsonIgnore]
        public Texture2D offTextureLightGuide;

        public bool FillInTexturesFromFolder(string path)
        {
            if (string.IsNullOrEmpty(sprite)) return false;
            texture = ReadTextureFromData(File.ReadAllBytes(Path.Combine(path, sprite)), Path.GetFileNameWithoutExtension(sprite));
            if (texture == null) return false;
            if (!string.IsNullOrEmpty(offSprite))
            {
                offTexture = ReadTextureFromData(File.ReadAllBytes(Path.Combine(path, offSprite)), Path.GetFileNameWithoutExtension(offSprite));
                string offTextureLightGuidePath = Path.Combine(path, Path.GetFileNameWithoutExtension(offSprite) + "_LightGuide.png");
                if (File.Exists(offTextureLightGuidePath))
                {
                    offTextureLightGuide = ReadTextureFromData(File.ReadAllBytes(offTextureLightGuidePath), Path.GetFileNameWithoutExtension(offTextureLightGuidePath));
                }
            }
            string textureLightGuidePath = Path.Combine(path, Path.GetFileNameWithoutExtension(sprite) + "_LightGuide.png");
            if (File.Exists(textureLightGuidePath))
            {
                textureLightGuide = ReadTextureFromData(File.ReadAllBytes(textureLightGuidePath), Path.GetFileNameWithoutExtension(textureLightGuidePath));
            }
            return true;
        }

        public void Write(BinaryWriter writer)
        {
            writer.Write(version);
            writer.Write(sprite);
            writer.Write(pivot[0]);
            writer.Write(pivot[1]);
            writer.Write(pixelsPerUnit);
            writer.Write(height);
            writer.Write(billboardHitboxRadius);
            writer.Write(WriterReaderExtensions.ConvertBoolArrayToByte(new bool[] { billboarded, solid, doubleSided }));

            byte[] encodedImageData = texture.EncodeToPNG();
            writer.Write(encodedImageData.Length);
            writer.Write(encodedImageData);
            if (offTexture == null)
            {
                writer.Write((int)0);
            }
            else
            {
                encodedImageData = offTexture.EncodeToPNG();
                writer.Write(encodedImageData.Length);
                writer.Write(encodedImageData);
            }
            if (textureLightGuide == null)
            {
                writer.Write((int)0);
            }
            else
            {
                encodedImageData = textureLightGuide.EncodeToPNG();
                writer.Write(encodedImageData.Length);
                writer.Write(encodedImageData);
            }
            if (offTextureLightGuide == null)
            {
                writer.Write((int)0);
            }
            else
            {
                encodedImageData = offTextureLightGuide.EncodeToPNG();
                writer.Write(encodedImageData.Length);
                writer.Write(encodedImageData);
            }
        }

        public static BillboardData ReadFrom(BinaryReader reader)
        {
            BillboardData data = new BillboardData();
            byte version = reader.ReadByte();
            data.sprite = reader.ReadString();
            data.pivot = new float[] { reader.ReadSingle(), reader.ReadSingle() };
            data.pixelsPerUnit = reader.ReadSingle();
            data.height = reader.ReadSingle();
            data.billboardHitboxRadius = reader.ReadSingle();
            bool[] readBools = WriterReaderExtensions.ConvertByteToBoolArray(reader.ReadByte());
            data.billboarded = readBools[0];
            data.solid = readBools[1];
            data.doubleSided = readBools[2];
            data.texture = data.ReadTexture(reader);
            data.offTexture = data.ReadTexture(reader, "_Off");
            data.textureLightGuide = data.ReadTexture(reader, "_LightGuide");
            data.offTextureLightGuide = data.ReadTexture(reader, "_Off_LightGuide");

            return data;
        }

        internal Texture2D ReadTextureFromData(byte[] data, string name)
        {
            Texture2D texture = new Texture2D(2, 2, TextureFormat.ARGB32, false);
            texture.filterMode = FilterMode.Point;
            if (ImageConversion.LoadImage(texture, data))
            {
                texture.name = name;
                return texture;
            }
            UnityEngine.Object.Destroy(texture);
            return null;
        }

        internal Texture2D ReadTexture(BinaryReader reader, string suffix = "")
        {
            int encodedImageDataLength = reader.ReadInt32();
            if (encodedImageDataLength <= 0) return null;
            Texture2D texture = new Texture2D(2, 2, TextureFormat.ARGB32, false);
            texture.filterMode = FilterMode.Point;
            if (ImageConversion.LoadImage(texture, reader.ReadBytes(encodedImageDataLength)))
            {
                texture.name = sprite + suffix;
                return texture;
            }
            UnityEngine.Object.Destroy(texture);
            return null;
        }

        public (GameObject, UnityEngine.Object[]) GenerateGameObject(bool forLight)
        {
            GameObject baseObject = new GameObject();
            baseObject.ConvertToPrefab(true);
            RendererContainer container = baseObject.AddComponent<RendererContainer>();
            bool usedBillboard = billboarded && (textureLightGuide == null && offTextureLightGuide == null);
            (GameObject, Renderer[], UnityEngine.Object[]) data = usedBillboard ? GenerateGameObjectBillboard() : GenerateGameObjectQuad();
            container.renderers = data.Item2;
            data.Item1.transform.SetParent(container.transform);
            if (!billboarded && forLight)
            {
                data.Item1.transform.eulerAngles = new Vector3(270f, 0f, 0f);
            }
            if (forLight)
            {
                data.Item1.transform.localPosition = Vector3.up * height;
            }
            // we reached a special case where we needed to fake being a sprite (primarily for light guided sprites, as the billboard shader does not properly support it)
            if (billboarded && !usedBillboard)
            {
                data.Item1.AddComponent<BillboardUpdater>();
                data.Item1.layer = LayerMask.NameToLayer("Ignore Raycast");
            }
            return (baseObject, data.Item3);
        }

        (GameObject, Renderer[], UnityEngine.Object[]) GenerateGameObjectBillboard()
        {
            UnityEngine.Object[] createdObjects = new UnityEngine.Object[1]; // one for the sprite
            GameObject newObject = new GameObject();
            newObject.ConvertToPrefab(true);
            newObject.name = texture.name;
            newObject.layer = LayerMask.NameToLayer("Billboard");
            SpriteRenderer renderer = newObject.AddComponent<SpriteRenderer>();
            renderer.material = new Material(spriteMaterial); // is this necessary???
            createdObjects[0] = AssetLoader.SpriteFromTexture2D(texture, new Vector2(pivot[0], pivot[1]), pixelsPerUnit);
            return (newObject, new Renderer[] { renderer }, createdObjects);
        }

        (GameObject, Renderer[], UnityEngine.Object[]) GenerateGameObjectQuad()
        {
            UnityEngine.Object[] createdObjects = new UnityEngine.Object[1];
            Material createdMaterial = new Material(inWorldMaterial);
            createdMaterial.name = texture.name + "_Material";
            createdMaterial.SetMainTexture(texture);
            if (textureLightGuide != null)
            {
                createdMaterial.SetTexture("_LightGuide", textureLightGuide);
            }
            createdObjects[0] = createdMaterial;
            GameObject quadSideA = LevelStudioPlugin.CreateQuad(texture.name, createdMaterial, Vector3.zero, Vector3.zero);
            quadSideA.name = texture.name;
            quadSideA.ConvertToPrefab(true);
            GameObject quadSideB = null;
            if (doubleSided && !billboarded)
            {
                quadSideB = LevelStudioPlugin.CreateQuad(texture.name, createdMaterial, Vector3.zero, new Vector3(0f, 180f, 0f));
                quadSideB.name = "SideB";
                quadSideB.transform.SetParent(quadSideA.transform, true);
            }
            ScaleTransform(quadSideA.transform, texture);
            Renderer[] createdRenderers = new Renderer[] { quadSideA.GetComponent<MeshRenderer>() };
            if (quadSideB != null)
            {
                createdRenderers = createdRenderers.AddToArray(quadSideB.GetComponent<MeshRenderer>());
            }
            return (quadSideA, createdRenderers, createdObjects);
        }

        void ScaleTransform(Transform t, Texture2D baseTex)
        {
            t.localScale = new Vector3(baseTex.width / pixelsPerUnit, baseTex.height / pixelsPerUnit);
        }
    }
}
