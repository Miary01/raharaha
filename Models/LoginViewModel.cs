using System.ComponentModel.DataAnnotations;
namespace raharaha.ViewModels;
public class LoginViewModel{
    [Required,StringLength(40),Display(Name = "Anarana" )]
    public string Anarana {get;set;}="";
    [Required, DataType(DataType.Password),Display(Name = "mot de passe")]
    public string Password {get; set; } = "";
}