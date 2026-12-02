namespace DeliveryService.Services;

public enum ChangePasswordResult { Changed, WrongCurrentPassword, WeakPassword, SameAsCurrent, NotFound }