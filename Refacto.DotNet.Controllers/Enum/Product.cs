using System.ComponentModel.DataAnnotations;

namespace Refacto.DotNet.Controllers.Entities
{
    public enum ProductType
    {
        [Display(Name = "NORMAL")]
        Normal,

        [Display(Name = "SEASONAL")]
        Seasonal,

        [Display(Name = "EXPIRABLE")]
        Expirable
    }
}