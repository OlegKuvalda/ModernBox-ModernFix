// Fixed by Oleg Kuvalda for WorldBox 0.51.2+
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using FMOD;
using FMODUnity;
using NeoModLoader.services;
using UnityEngine;

namespace ModernBox
{
    public class PlayWavDirectly
    {
        public static PlayWavDirectly _instance;
        public static PlayWavDirectly Instance => _instance ??= new PlayWavDirectly();

        private FMOD.System fmodSystem;
        private ChannelGroup masterChannelGroup;
        private readonly Dictionary<string, FMOD.Sound> _soundCache = new Dictionary<string, FMOD.Sound>(StringComparer.OrdinalIgnoreCase);

        public FMOD.VECTOR fmodPosition;
        public FMOD.VECTOR zeroVel;

        public PlayWavDirectly()
        {
            InitializeFMODSystem();
        }

        private void InitializeFMODSystem()
        {
            var result = RuntimeManager.StudioSystem.getCoreSystem(out fmodSystem);
            if (result != FMOD.RESULT.OK)
            {
                LogService.LogError($"Failed to initialize FMOD Core System. Result: {result}");
                return;
            }

            result = fmodSystem.getMasterChannelGroup(out masterChannelGroup);
            if (result != FMOD.RESULT.OK)
            {
                LogService.LogError($"Failed to retrieve master channel group. Result: {result}");
            }
        }

        private bool TryGetOrCreateSound(string filePath, out FMOD.Sound sound)
        {
            if (_soundCache.TryGetValue(filePath, out sound) && sound.hasHandle())
            {
                return true;
            }

            if (!File.Exists(filePath))
            {
                LogService.LogError($"File not found at path: {filePath}");
                sound = default;
                return false;
            }

            RESULT result = fmodSystem.createSound(filePath, MODE.DEFAULT, out sound);
            if (result != RESULT.OK)
            {
                LogService.LogError($"FMOD failed to create sound: {result}");
                return false;
            }

            _soundCache[filePath] = sound;
            return true;
        }

        public void PlaySoundFromFile(string filePath)
        {
            try
            {
                if (!TryGetOrCreateSound(filePath, out FMOD.Sound sound))
                {
                    return;
                }

                Channel channel;
                RESULT result = fmodSystem.playSound(sound, masterChannelGroup, false, out channel);
                if (result != RESULT.OK)
                {
                    LogService.LogError($"FMOD failed to play sound: {result}");
                    return;
                }
            }
            catch (Exception ex)
            {
                LogService.LogError($"Error while playing sound: {ex.Message}");
            }
        }

        public void PlaySoundAtPosition(string filePath, Vector3 position)
        {
            try
            {
                if (!TryGetOrCreateSound(filePath, out FMOD.Sound sound))
                {
                    return;
                }

                Channel channel;
                RESULT result = fmodSystem.playSound(sound, masterChannelGroup, false, out channel);
                if (result != RESULT.OK)
                {
                    LogService.LogError($"FMOD failed to play sound: {result}");
                    return;
                }

                Camera mainCam = Camera.main;
                Vector3 listenerPosition = mainCam != null ? mainCam.transform.position : Vector3.zero;
                Vector3 sourcePosition = position;
                zeroVel = new FMOD.VECTOR { x = 0f, y = 0f, z = 0f };

                float normalizedDistance = Mathf.Clamp01(Vector3.Distance(sourcePosition, listenerPosition) / 300.0f);
                channel.setVolume(1f * (1f - normalizedDistance));
            }
            catch (Exception ex)
            {
                LogService.LogError($"Error while playing sound: {ex.Message}");
            }
        }

        public void StopAllSounds()
        {
            var result = masterChannelGroup.stop();
            if (result != RESULT.OK)
            {
                LogService.LogError($"Failed to stop all sounds. Result: {result}");
            }
        }
    }
}

namespace TuxModLoader.Reflection
{
    public static class ReflectionHelper
    {
        private const BindingFlags AllFlags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
        private static readonly ConcurrentDictionary<(Type, string), MethodInfo> MethodCache = new ConcurrentDictionary<(Type, string), MethodInfo>();
        private static readonly ConcurrentDictionary<(Type, string), FieldInfo> FieldCache = new ConcurrentDictionary<(Type, string), FieldInfo>();
        private static readonly ConcurrentDictionary<(Type, string), PropertyInfo> PropertyCache = new ConcurrentDictionary<(Type, string), PropertyInfo>();
        private static readonly ConcurrentDictionary<string, Type> TypeCache = new ConcurrentDictionary<string, Type>();

        private static MethodInfo GetCachedMethod(Type type, string methodName)
        {
            return MethodCache.GetOrAdd((type, methodName), k => k.Item1.GetMethod(k.Item2, AllFlags));
        }

        private static FieldInfo GetCachedField(Type type, string fieldName)
        {
            return FieldCache.GetOrAdd((type, fieldName), k => k.Item1.GetField(k.Item2, AllFlags));
        }

        private static PropertyInfo GetCachedProperty(Type type, string propertyName)
        {
            return PropertyCache.GetOrAdd((type, propertyName), k => k.Item1.GetProperty(k.Item2, AllFlags));
        }

        private static Type GetCachedType(string typeName)
        {
            return TypeCache.GetOrAdd(typeName, Type.GetType);
        }

        public static object InvokeMethod(object target, string methodName, params object[] parameters)
        {
            Type type = target.GetType();
            MethodInfo method = GetCachedMethod(type, methodName);
            if (method == null)
            {
                throw new MissingMethodException(type.Name, methodName);
            }
            return method.Invoke(target, parameters);
        }

        public static T GetFieldValue<T>(object target, string fieldName)
        {
            Type type = target.GetType();
            FieldInfo field = GetCachedField(type, fieldName);
            if (field == null)
            {
                throw new MissingFieldException(type.Name, fieldName);
            }
            return (T)field.GetValue(target);
        }

        public static T GetStaticFieldValue<T>(Type type, string fieldName)
        {
            FieldInfo field = GetCachedField(type, fieldName);
            if (field == null)
            {
                throw new MissingFieldException(type.Name, fieldName);
            }
            return (T)field.GetValue(null);
        }

        public static void SetFieldValue(object target, string fieldName, object value)
        {
            Type type = target.GetType();
            FieldInfo field = GetCachedField(type, fieldName);
            if (field == null)
            {
                throw new MissingFieldException(type.Name, fieldName);
            }
            field.SetValue(target, value);
        }

        public static void SetStaticFieldValue(Type type, string fieldName, object value)
        {
            FieldInfo field = GetCachedField(type, fieldName);
            if (field == null)
            {
                throw new MissingFieldException(type.Name, fieldName);
            }
            field.SetValue(null, value);
        }

        public static T GetPropertyValue<T>(object target, string propertyName)
        {
            Type type = target.GetType();
            PropertyInfo property = GetCachedProperty(type, propertyName);
            if (property == null)
            {
                throw new MissingMemberException(type.Name, propertyName);
            }
            return (T)property.GetValue(target);
        }

        public static void SetPropertyValue(object target, string propertyName, object value)
        {
            Type type = target.GetType();
            PropertyInfo property = GetCachedProperty(type, propertyName);
            if (property == null)
            {
                throw new MissingMemberException(type.Name, propertyName);
            }
            property.SetValue(target, value);
        }

        public static T CreateInstance<T>(string typeName)
        {
            Type type = GetCachedType(typeName);
            if (type == null)
            {
                throw new TypeLoadException($"Could not load type: {typeName}");
            }
            return (T)Activator.CreateInstance(type);
        }

        public static object InvokeStaticMethod(string typeName, string methodName, params object[] parameters)
        {
            Type type = GetCachedType(typeName);
            if (type == null)
            {
                throw new TypeLoadException($"Could not load type: {typeName}");
            }
            MethodInfo method = GetCachedMethod(type, methodName);
            if (method == null)
            {
                throw new MissingMethodException(typeName, methodName);
            }
            return method.Invoke(null, parameters);
        }
    }
}
