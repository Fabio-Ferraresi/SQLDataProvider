Imports Microsoft.IdentityModel.Tokens
Imports Objects
Imports System.IdentityModel.Tokens.Jwt
Imports System.IO
Imports System.Runtime.CompilerServices
Imports System.Security.Cryptography
Imports System.Text

Public Class _token
    Public Shared Function GenerateToken(ByVal license As License) As String
        Dim value As String = ""
        Dim Jws As New JwtSettings

        Try

            Dim claimsList As New List(Of System.Security.Claims.Claim) From {
                            New System.Security.Claims.Claim("xGuid", license.xGuid),
                            New System.Security.Claims.Claim("License", license.Guid),
                            New System.Security.Claims.Claim("Server", license.Server),
                            New System.Security.Claims.Claim("DataBase", license.DataBase),
                            New System.Security.Claims.Claim("Password", license.Password),
                            New System.Security.Claims.Claim("Redis", license.Redis)
}

            If license.Guid <> "7f6633f1-5ea0-4d26-b0f4-3fff70ce72f3" Then
                claimsList.Add(New System.Security.Claims.Claim("Company", license.Company))
                claimsList.Add(New System.Security.Claims.Claim("Country", license.Country))
            End If

            Dim claims As System.Security.Claims.Claim() = claimsList.ToArray()

            Dim token = New JwtSecurityToken(expires:=DateTime.Now.AddMinutes(JwtSettings.ValidityInMinutes),
                                                 notBefore:=DateTime.Now, claims:=claims,
                                                 issuer:=JwtSettings.Issuer,
                                                 audience:=JwtSettings.Audience,
                                                 signingCredentials:=New SigningCredentials(New SymmetricSecurityKey(Encoding.UTF8.GetBytes(JwtSettings.key)), SecurityAlgorithms.HmacSha256))

            value = New JwtSecurityTokenHandler().WriteToken(token)
            Return value
        Catch ex As Exception
            Console.Write(ex.ToString())
            Return ""
        End Try
    End Function

    Class JwtSettings
        Shared Property key As String = "246271a6-4603-405f-bf9b-18c200b5f5f5"
        Shared Property Audience As String = "http://localhost:5001"
        Shared Property Issuer As String = "http://localhost:7001"
        Shared Property ValidityInMinutes As Integer = 144000


    End Class
End Class
'Imports System
'Imports System.IO
'Imports System.Security.Cryptography
'Imports System.Text

Public Module TokenGenerator
    Private ReadOnly key As Byte() = Encoding.UTF8.GetBytes("tkgy57w£0?k34d#tkgy567w£?k34d#") ' Must be 32 bytes for AES-256
    Private ReadOnly iv As Byte() = Encoding.UTF8.GetBytes("tkgy56w£0?k34d#") ' Must be 16 bytes

    <Extension>
    Public Function EncryptString(input As String) As String
        Using aes As Aes = Aes.Create()
            aes.Key = key
            aes.IV = iv

            Using encryptor As ICryptoTransform = aes.CreateEncryptor(aes.Key, aes.IV)
                Using ms As New MemoryStream()
                    Using cs As New CryptoStream(ms, encryptor, CryptoStreamMode.Write)
                        Using sw As New StreamWriter(cs)
                            sw.Write(input)
                        End Using
                    End Using
                    Return Convert.ToBase64String(ms.ToArray())
                End Using
            End Using
        End Using
    End Function
    <Extension>
    Public Function DecryptString(encrypted As String) As String
        Using aes As Aes = Aes.Create()
            aes.Key = key
            aes.IV = iv

            Using decryptor As ICryptoTransform = aes.CreateDecryptor(aes.Key, aes.IV)
                Using ms As New MemoryStream(Convert.FromBase64String(encrypted))
                    Using cs As New CryptoStream(ms, decryptor, CryptoStreamMode.Read)
                        Using sr As New StreamReader(cs)
                            Return sr.ReadToEnd()
                        End Using
                    End Using
                End Using
            End Using
        End Using
    End Function

End Module