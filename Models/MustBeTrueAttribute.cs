using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace NET108_LAB3_NHOM2_SD22301.Models
{
    /// <summary>
    /// Bắt buộc checkbox phải được tick (bool = true).
    /// Thay cho [Range(typeof(bool),"true","true")] vốn làm jQuery Unobtrusive
    /// sinh rule "range" so sánh sai trên checkbox.
    /// </summary>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = false)]
    public class MustBeTrueAttribute : ValidationAttribute, IClientModelValidator
    {
        public MustBeTrueAttribute()
        {
            ErrorMessage = "Vui lòng xác nhận/đồng ý";
        }

        public override bool IsValid(object? value) => value is bool b && b;

        public void AddValidation(ClientModelValidationContext context)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            MergeAttribute(context, "data-val", "true");
            MergeAttribute(context, "data-val-mustbetrue", ErrorMessage ?? "Trường này bắt buộc");
        }

        private static void MergeAttribute(ClientModelValidationContext context, string key, string value)
        {
            if (context.Attributes.ContainsKey(key))
                context.Attributes[key] = value;
            else
                context.Attributes.Add(key, value);
        }
    }
}
