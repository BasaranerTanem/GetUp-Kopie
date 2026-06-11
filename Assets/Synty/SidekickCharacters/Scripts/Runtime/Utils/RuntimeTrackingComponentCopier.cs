// Copyright (c) 2026 Synty Studios Limited. All rights reserved.
//
// Use of this software is subject to the terms and conditions of the Synty Studios End User Licence Agreement (EULA)
// available at: https://syntystore.com/pages/end-user-licence-agreement
//
// For additional details, see the LICENSE.MD file bundled with this software.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace Synty.SidekickCharacters.Utils
{
    /// <summary>
    /// Copies runtime tracking components from an example tracked template into a generated character.
    /// </summary>
    public static class RuntimeTrackingComponentCopier
    {
        /// <summary>
        /// Copies all non-Transform components from the source prefab hierarchy to the matching target hierarchy.
        /// </summary>
        /// <param name="sourceTemplate">Source GameObject containing the tracking setup.</param>
        /// <param name="targetCharacter">Target generated character GameObject.</param>
        public static void CopyTrackingComponents(GameObject sourceTemplate, GameObject targetCharacter)
        {
            if (sourceTemplate == null || targetCharacter == null)
            {
                return;
            }

            CopyComponentsRecursive(sourceTemplate.transform, targetCharacter.transform, sourceTemplate.transform, targetCharacter.transform);
        }

        private static void CopyComponentsRecursive(Transform sourceTransform, Transform targetTransform, Transform sourceRoot, Transform targetRoot)
        {
            if (sourceTransform == null || targetTransform == null)
            {
                return;
            }

            foreach (Component sourceComponent in sourceTransform.GetComponents<Component>())
            {
                if (sourceComponent is Transform)
                {
                    continue;
                }

                CopyComponentToTarget(sourceComponent, targetTransform.gameObject, sourceRoot, targetRoot);
            }

            for (int i = 0; i < sourceTransform.childCount; i++)
            {
                Transform sourceChild = sourceTransform.GetChild(i);
                Transform targetChild = targetTransform.Find(sourceChild.name);

                if (targetChild != null)
                {
                    CopyComponentsRecursive(sourceChild, targetChild, sourceRoot, targetRoot);
                }
            }
        }

        private static Component CopyComponentToTarget(Component source, GameObject target, Transform sourceRoot, Transform targetRoot)
        {
            Type type = source.GetType();
            Component existingComponent = target.GetComponent(type);
            if (existingComponent != null)
            {
                return existingComponent;
            }

            Component copy = target.AddComponent(type);
            if (copy == null)
            {
                return null;
            }

            BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

            foreach (FieldInfo field in type.GetFields(flags))
            {
                if (field.IsLiteral || field.IsInitOnly || field.IsStatic || field.IsNotSerialized)
                {
                    continue;
                }

                if (string.Equals(field.Name, "m_Script", StringComparison.Ordinal))
                {
                    continue;
                }

                try
                {
                    object sourceValue = field.GetValue(source);
                    field.SetValue(copy, RemapValue(sourceValue, sourceRoot, targetRoot));
                }
                catch
                {
                    // Ignore fields that cannot be copied at runtime.
                }
            }

            foreach (PropertyInfo property in type.GetProperties(flags))
            {
                if (!property.CanRead || !property.CanWrite || property.GetIndexParameters().Length > 0)
                {
                    continue;
                }

                if (string.Equals(property.Name, "name", StringComparison.Ordinal)
                    || string.Equals(property.Name, "tag", StringComparison.Ordinal)
                    || string.Equals(property.Name, "hideFlags", StringComparison.Ordinal))
                {
                    continue;
                }

                try
                {
                    object sourceValue = property.GetValue(source);
                    property.SetValue(copy, RemapValue(sourceValue, sourceRoot, targetRoot));
                }
                catch
                {
                    // Ignore properties that cannot be set at runtime.
                }
            }

            return copy;
        }

        private static object RemapValue(object value, Transform sourceRoot, Transform targetRoot)
        {
            if (value == null)
            {
                return null;
            }

            if (value is Transform sourceTransform)
            {
                return FindMatchingTransform(sourceTransform, sourceRoot, targetRoot);
            }

            if (value is GameObject sourceGameObject)
            {
                return FindMatchingGameObject(sourceGameObject, sourceRoot, targetRoot);
            }

            if (value is Component sourceComponent)
            {
                return FindMatchingComponent(sourceComponent, sourceRoot, targetRoot);
            }

            if (value is Array sourceArray)
            {
                Type elementType = value.GetType().GetElementType();
                Array newArray = Array.CreateInstance(elementType, sourceArray.Length);

                for (int i = 0; i < sourceArray.Length; i++)
                {
                    newArray.SetValue(RemapValue(sourceArray.GetValue(i), sourceRoot, targetRoot), i);
                }

                return newArray;
            }

            if (value is IList sourceList)
            {
                Type listType = value.GetType();
                IList newList;

                try
                {
                    newList = (IList)Activator.CreateInstance(listType);
                }
                catch
                {
                    return value;
                }

                foreach (var element in sourceList)
                {
                    newList.Add(RemapValue(element, sourceRoot, targetRoot));
                }

                return newList;
            }

            return value;
        }

        private static Transform FindMatchingTransform(Transform sourceTransform, Transform sourceRoot, Transform targetRoot)
        {
            if (sourceTransform == null)
            {
                return null;
            }

            if (sourceTransform == sourceRoot)
            {
                return targetRoot;
            }

            string path = GetTransformPath(sourceTransform, sourceRoot);
            if (!string.IsNullOrEmpty(path))
            {
                Transform targetTransform = targetRoot.Find(path);
                if (targetTransform != null)
                {
                    return targetTransform;
                }
            }

            return FindChildByNameRecursive(targetRoot, sourceTransform.name);
        }

        private static string GetTransformPath(Transform transform, Transform root)
        {
            if (transform == null || root == null)
            {
                return null;
            }

            if (transform == root)
            {
                return string.Empty;
            }

            string path = transform.name;
            Transform current = transform.parent;

            while (current != null && current != root)
            {
                path = current.name + "/" + path;
                current = current.parent;
            }

            return path;
        }

        private static GameObject FindMatchingGameObject(GameObject source, Transform sourceRoot, Transform targetRoot)
        {
            if (source == null)
            {
                return null;
            }

            return FindMatchingTransform(source.transform, sourceRoot, targetRoot)?.gameObject;
        }

        private static Component FindMatchingComponent(Component sourceComponent, Transform sourceRoot, Transform targetRoot)
        {
            if (sourceComponent == null)
            {
                return null;
            }

            Transform matchingTransform = FindMatchingTransform(sourceComponent.transform, sourceRoot, targetRoot);
            return matchingTransform?.GetComponent(sourceComponent.GetType());
        }

        private static Transform FindChildByNameRecursive(Transform parent, string name)
        {
            if (parent.name == name)
            {
                return parent;
            }

            for (int i = 0; i < parent.childCount; i++)
            {
                Transform found = FindChildByNameRecursive(parent.GetChild(i), name);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }
    }
}
