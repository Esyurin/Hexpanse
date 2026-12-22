using Hexpanse.Network;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Network
{
    public sealed class CredentialRulesTests
    {
        [TestCase("", "password", CredentialIssue.EmailMissing)]
        [TestCase("a", "password", CredentialIssue.EmailMalformed)]
        [TestCase("a@b", "password", CredentialIssue.EmailMalformed)]
        [TestCase("a@@b.c", "password", CredentialIssue.EmailMalformed)]
        [TestCase("@b.c", "password", CredentialIssue.EmailMalformed)]
        [TestCase("a@.c", "password", CredentialIssue.EmailMalformed)]
        [TestCase("a@b.", "password", CredentialIssue.EmailMalformed)]
        [TestCase("a b@c.d", "password", CredentialIssue.EmailMalformed)]
        [TestCase("a@b.c", "", CredentialIssue.PasswordMissing)]
        [TestCase("a@b.c", " ", CredentialIssue.None)]
        public void CheckLogin_ReturnsFirstIssue(string email, string password, CredentialIssue expected)
        {
            Assert.That(CredentialRules.CheckLogin(email, password), Is.EqualTo(expected));
        }

        [TestCase("a", "123456", CredentialIssue.EmailMalformed)]
        [TestCase("a@b.c", "", CredentialIssue.PasswordMissing)]
        [TestCase("a@b.c", "12345", CredentialIssue.PasswordTooShort)]
        [TestCase("a@b.c", "123456", CredentialIssue.None)]
        public void CheckSignUp_AlsoChecksPasswordLength(string email, string password, CredentialIssue expected)
        {
            Assert.That(CredentialRules.CheckSignUp(email, password), Is.EqualTo(expected));
        }

        [Test]
        public void NormalizeEmail_TrimsOuterSpaces()
        {
            Assert.That(CredentialRules.NormalizeEmail(" a@b.c "), Is.EqualTo("a@b.c"));
        }

        [TestCase(' ', true)]
        [TestCase('~', true)]
        [TestCase('가', false)]
        [TestCase('\u007f', false)]
        public void IsAllowedCharacter_AllowsPrintableAsciiOnly(char character, bool expected)
        {
            Assert.That(CredentialRules.IsAllowedCharacter(character), Is.EqualTo(expected));
        }
    }
}
