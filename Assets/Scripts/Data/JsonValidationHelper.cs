using System;
using System.Globalization;
using HexStrategy.Core.Entities;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace HexStrategy.Data
{
    internal static class JsonValidationHelper
    {
        public static JObject ParseRootObject(
            string json,
            string sourceName,
            Func<string, Exception> exceptionFactory)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                throw exceptionFactory($"JSON source '{sourceName}' is empty.");
            }

            try
            {
                var settings = new JsonLoadSettings
                {
                    DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error
                };

                JToken token = JToken.Parse(json, settings);
                if (!(token is JObject root))
                {
                    throw exceptionFactory($"JSON root in '{sourceName}' must be an object.");
                }

                return root;
            }
            catch (JsonException ex)
            {
                throw CreateWrappedException(
                    exceptionFactory,
                    $"Malformed JSON syntax in '{sourceName}': {ex.Message}",
                    ex);
            }
        }

        public static JObject RequireObject(
            JObject parent,
            string propertyName,
            string context,
            Func<string, Exception> exceptionFactory)
        {
            JToken token = RequireToken(parent, propertyName, context, exceptionFactory);
            if (!(token is JObject obj))
            {
                throw exceptionFactory($"Property '{propertyName}' in {context} must be a JSON object.");
            }

            return obj;
        }

        public static JArray RequireArray(
            JObject parent,
            string propertyName,
            string context,
            Func<string, Exception> exceptionFactory)
        {
            JToken token = RequireToken(parent, propertyName, context, exceptionFactory);
            if (!(token is JArray array))
            {
                throw exceptionFactory($"Property '{propertyName}' in {context} must be a JSON array.");
            }

            return array;
        }

        public static string RequireString(
            JObject parent,
            string propertyName,
            string context,
            Func<string, Exception> exceptionFactory)
        {
            JToken token = RequireToken(parent, propertyName, context, exceptionFactory);
            if (token.Type != JTokenType.String)
            {
                throw exceptionFactory($"Property '{propertyName}' in {context} must be a string.");
            }

            string value = token.Value<string>();
            if (string.IsNullOrWhiteSpace(value))
            {
                throw exceptionFactory($"Property '{propertyName}' in {context} cannot be empty.");
            }

            return value;
        }

        public static int RequireInt(
            JObject parent,
            string propertyName,
            string context,
            Func<string, Exception> exceptionFactory)
        {
            JToken token = RequireToken(parent, propertyName, context, exceptionFactory);
            if (token.Type != JTokenType.Integer)
            {
                throw exceptionFactory($"Property '{propertyName}' in {context} must be an integer.");
            }

            try
            {
                return token.Value<int>();
            }
            catch (OverflowException ex)
            {
                throw CreateWrappedException(
                    exceptionFactory,
                    $"Integer overflow for property '{propertyName}' in {context}.",
                    ex);
            }
        }

        public static float RequireFloat(
            JObject parent,
            string propertyName,
            string context,
            Func<string, Exception> exceptionFactory)
        {
            JToken token = RequireToken(parent, propertyName, context, exceptionFactory);
            if (token.Type != JTokenType.Float && token.Type != JTokenType.Integer)
            {
                throw exceptionFactory($"Property '{propertyName}' in {context} must be a number.");
            }

            float value = token.Value<float>();
            if (float.IsNaN(value) || float.IsInfinity(value))
            {
                throw exceptionFactory($"Property '{propertyName}' in {context} must be a finite number.");
            }

            return value;
        }

        public static bool RequireBool(
            JObject parent,
            string propertyName,
            string context,
            Func<string, Exception> exceptionFactory)
        {
            JToken token = RequireToken(parent, propertyName, context, exceptionFactory);
            if (token.Type != JTokenType.Boolean)
            {
                throw exceptionFactory($"Property '{propertyName}' in {context} must be a boolean.");
            }

            return token.Value<bool>();
        }

        public static string OptionalString(
            JObject parent,
            string propertyName,
            string defaultValue,
            string context,
            Func<string, Exception> exceptionFactory)
        {
            if (parent == null || !parent.TryGetValue(propertyName, out JToken token) || token.Type == JTokenType.Null)
            {
                return defaultValue;
            }

            if (token.Type != JTokenType.String)
            {
                throw exceptionFactory($"Property '{propertyName}' in {context} must be a string.");
            }

            return token.Value<string>();
        }

        public static int OptionalInt(
            JObject parent,
            string propertyName,
            int defaultValue,
            string context,
            Func<string, Exception> exceptionFactory)
        {
            if (parent == null || !parent.TryGetValue(propertyName, out JToken token) || token.Type == JTokenType.Null)
            {
                return defaultValue;
            }

            if (token.Type != JTokenType.Integer)
            {
                throw exceptionFactory($"Property '{propertyName}' in {context} must be an integer.");
            }

            try
            {
                return token.Value<int>();
            }
            catch (OverflowException ex)
            {
                throw CreateWrappedException(
                    exceptionFactory,
                    $"Integer overflow for property '{propertyName}' in {context}.",
                    ex);
            }
        }

        public static float OptionalFloat(
            JObject parent,
            string propertyName,
            float defaultValue,
            string context,
            Func<string, Exception> exceptionFactory)
        {
            if (parent == null || !parent.TryGetValue(propertyName, out JToken token) || token.Type == JTokenType.Null)
            {
                return defaultValue;
            }

            if (token.Type != JTokenType.Float && token.Type != JTokenType.Integer)
            {
                throw exceptionFactory($"Property '{propertyName}' in {context} must be a number.");
            }

            float value = token.Value<float>();
            if (float.IsNaN(value) || float.IsInfinity(value))
            {
                throw exceptionFactory($"Property '{propertyName}' in {context} must be a finite number.");
            }

            return value;
        }

        public static bool OptionalBool(
            JObject parent,
            string propertyName,
            bool defaultValue,
            string context,
            Func<string, Exception> exceptionFactory)
        {
            if (parent == null || !parent.TryGetValue(propertyName, out JToken token) || token.Type == JTokenType.Null)
            {
                return defaultValue;
            }

            if (token.Type != JTokenType.Boolean)
            {
                throw exceptionFactory($"Property '{propertyName}' in {context} must be a boolean.");
            }

            return token.Value<bool>();
        }

        public static TEnum RequireEnum<TEnum>(
            JObject parent,
            string propertyName,
            string context,
            Func<string, Exception> exceptionFactory) where TEnum : struct, Enum
        {
            string raw = RequireString(parent, propertyName, context, exceptionFactory);
            return ParseStrictEnum<TEnum>(raw, $"{context}.{propertyName}", exceptionFactory);
        }

        public static TEnum? OptionalNullableEnum<TEnum>(
            JObject parent,
            string propertyName,
            string context,
            Func<string, Exception> exceptionFactory) where TEnum : struct, Enum
        {
            if (!parent.TryGetValue(propertyName, out JToken token))
            {
                throw exceptionFactory($"Missing required property '{propertyName}' in {context}.");
            }

            if (token.Type == JTokenType.Null)
            {
                return null;
            }

            if (token.Type != JTokenType.String)
            {
                throw exceptionFactory($"Property '{propertyName}' in {context} must be a string or null.");
            }

            string raw = token.Value<string>();
            if (string.IsNullOrWhiteSpace(raw))
            {
                throw exceptionFactory($"Property '{propertyName}' in {context} cannot be an empty string.");
            }

            return ParseStrictEnum<TEnum>(raw, $"{context}.{propertyName}", exceptionFactory);
        }

        public static TEnum ParseStrictEnum<TEnum>(
            string rawValue,
            string context,
            Func<string, Exception> exceptionFactory) where TEnum : struct, Enum
        {
            if (string.IsNullOrWhiteSpace(rawValue))
            {
                throw exceptionFactory($"Enum value in {context} cannot be empty.");
            }

            // Reject numeric strings (e.g. "99") so only valid named enum members are accepted
            if (int.TryParse(rawValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out _))
            {
                throw exceptionFactory($"Numeric enum value '{rawValue}' is not allowed in {context}.");
            }

            if (!Enum.TryParse(rawValue, ignoreCase: false, out TEnum parsed) || !Enum.IsDefined(typeof(TEnum), parsed))
            {
                throw exceptionFactory($"Unknown {typeof(TEnum).Name} value '{rawValue}' in {context}.");
            }

            return parsed;
        }

        public static DateTime RequireUtcDateTime(
            JObject parent,
            string propertyName,
            string context,
            Func<string, Exception> exceptionFactory)
        {
            JToken token = RequireToken(parent, propertyName, context, exceptionFactory);
            if (token.Type == JTokenType.Date)
            {
                DateTime dt = token.Value<DateTime>();
                return dt.Kind == DateTimeKind.Utc ? dt : dt.ToUniversalTime();
            }

            if (token.Type != JTokenType.String)
            {
                throw exceptionFactory($"Property '{propertyName}' in {context} must be an ISO-8601 date string.");
            }

            string raw = token.Value<string>();
            if (!DateTime.TryParse(
                    raw,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal,
                    out DateTime parsed))
            {
                throw exceptionFactory($"Invalid ISO-8601 date '{raw}' for '{propertyName}' in {context}.");
            }

            return parsed.Kind == DateTimeKind.Utc ? parsed : parsed.ToUniversalTime();
        }

        public static HexCoord RequireHexCoord(
            JObject coordObject,
            string context,
            Func<string, Exception> exceptionFactory)
        {
            int q = RequireInt(coordObject, "q", context, exceptionFactory);
            int r = RequireInt(coordObject, "r", context, exceptionFactory);
            return new HexCoord(q, r);
        }

        private static JToken RequireToken(
            JObject parent,
            string propertyName,
            string context,
            Func<string, Exception> exceptionFactory)
        {
            if (parent == null || !parent.TryGetValue(propertyName, out JToken token) || token.Type == JTokenType.Null)
            {
                throw exceptionFactory($"Missing required property '{propertyName}' in {context}.");
            }

            return token;
        }

        private static Exception CreateWrappedException(
            Func<string, Exception> exceptionFactory,
            string message,
            Exception inner)
        {
            Exception created = exceptionFactory(message);
            if (created is HexStrategy.Core.Exceptions.InvalidLevelDataException)
            {
                return new HexStrategy.Core.Exceptions.InvalidLevelDataException(message, inner);
            }

            if (created is HexStrategy.Core.Exceptions.SaveCorruptedException)
            {
                return new HexStrategy.Core.Exceptions.SaveCorruptedException(message, inner);
            }

            return created;
        }
    }
}
