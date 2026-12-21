using System.ComponentModel.DataAnnotations;
namespace raharaha.ViewModels;
public class RegisterViewModel{
    [Required , StringLength(40),Display(Name = "Anarana")]
    public string Pseudo {get;set;} = "";
    [Required , DataType(DataType.Password),Display(Name = "mot de passe")]
    public string Password {get; set;} = "";
    [Required, DataType(DataType.Password), Compare(nameof(Password)), Display(Name = "mot de passe 2")]
    public string ConfirmPass {get;set;} ="";
}