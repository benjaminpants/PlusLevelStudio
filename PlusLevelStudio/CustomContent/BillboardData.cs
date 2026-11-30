using MTM101BaldAPI;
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
        public static Material spriteMaterial;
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

        public void Write(BinaryWriter writer, Texture2D texture, Texture2D offTexture, Texture2D textureLightGuide, Texture2D offTextureLightGuide)
        {
            writer.Write(version);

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

        public GameObject GenerateGameObject(Texture2D texture, Texture2D offTexture, Texture2D textureLightGuide, Texture2D offTextureLightGuide, bool forLight)
        {
            GameObject baseObject = new GameObject();
            baseObject.ConvertToPrefab(true);
            RendererContainer container = baseObject.AddComponent<RendererContainer>();
            (GameObject, Renderer[], UnityEngine.Object[]) data = billboarded ? GenerateGameObjectBillboard(texture, offTexture, textureLightGuide, offTextureLightGuide) : GenerateGameObjectQuad(texture, offTexture, textureLightGuide, offTextureLightGuide);
            container.renderers = data.Item2;
            data.Item1.transform.SetParent(container.transform);
            if (!billboarded && forLight)
            {
                data.Item1.transform.eulerAngles = new Vector3(270f, 0f, 0f);
            }
            return baseObject;
        }

        (GameObject, Renderer[], UnityEngine.Object[]) GenerateGameObjectBillboard(Texture2D texture, Texture2D offTexture, Texture2D textureLightGuide, Texture2D offTextureLightGuide)
        {
            UnityEngine.Object[] createdObjects = new UnityEngine.Object[2]; // one for the sprite, one for the material.
            GameObject newObject = new GameObject();
            newObject.ConvertToPrefab(true);
            newObject.name = texture.name;
            newObject.layer = LayerMask.NameToLayer("Billboard");
            SpriteRenderer renderer = newObject.AddComponent<SpriteRenderer>();
            renderer.material = new Material(spriteMaterial);
            renderer.material.name = texture.name + "_Material";
            renderer.material.SetMainTexture(texture);
            if (textureLightGuide != null)
            {
                renderer.material.SetTexture("_LightGuide", textureLightGuide);
            }
            return (newObject, new Renderer[] { renderer }, createdObjects);
        }

        (GameObject, Renderer[], UnityEngine.Object[]) GenerateGameObjectQuad(Texture2D texture, Texture2D offTexture, Texture2D textureLightGuide, Texture2D offTextureLightGuide)
        {
            GameObject quadSideA = LevelStudioPlugin.CreateQuad(texture.name, inWorldMaterial, Vector3.zero, Vector3.zero);
            GameObject quadSideB = LevelStudioPlugin.CreateQuad(texture.name, inWorldMaterial, Vector3.zero, new Vector3(0f,180f,0f));
            throw new NotImplementedException();
        }
    }
}
