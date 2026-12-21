using System.ComponentModel.DataAnnotations;
namespace raharaha.ViewModels;
public class RegisterViewModel{
    [Required , StringLength(40),Display(Name = "Anarana")]
    public string Pseudo {get;set;} = "";
    [Required , DataType(DataType.Password),Display(Name = "mot de passe")]
    public string Password {get; set;} = "";
    [Compare(nameof(Password))]
    public string ConfirmPass {get;set;} ="";
}