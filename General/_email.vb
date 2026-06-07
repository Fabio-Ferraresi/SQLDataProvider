Imports System.Net
Imports System.Net.Mail
Imports Objects
Imports System.Security.Cryptography
Imports System.Text

Module _email
    Function GenerateToken() As String
        Using rng As New RNGCryptoServiceProvider()
            Dim tokenData(31) As Byte
            rng.GetBytes(tokenData)
            Return Convert.ToBase64String(tokenData)
        End Using
    End Function


    Sub SendEmail(info As EMail)
        Dim fromAddress As New MailAddress(info.Sender, "Fox-BM")
        Dim toAddress As New MailAddress(info.Recipient, info.Name)

        Dim smtp As New SmtpClient() With {
            .Host = "mail.privateemail.com",
            .Port = 587, ' Use 465 for SSL or 587 for TLS
            .EnableSsl = True, ' Set to True to enable SSL/TLS
            .DeliveryMethod = SmtpDeliveryMethod.Network,
            .UseDefaultCredentials = False,
            .Credentials = New NetworkCredential(fromAddress.Address, "infofoxbmmailbox")
        }

        Using message As New MailMessage(fromAddress, toAddress)
            message.Subject = info.Subject
            message.Body = info.Body
            smtp.Send(message)
        End Using
    End Sub

End Module
