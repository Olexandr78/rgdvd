"""Deterministic arcade-sim vehicle dynamics for RGDVD.

The model keeps the public API used by the game while adding tyre-force
limits, progressive grip loss, load transfer estimates and stable integration.
It is intentionally dependency-free and tuned for a 30 Hz game update.
"""
from __future__ import annotations

from dataclasses import dataclass
import math


@dataclass(slots=True)
class Controls:
    throttle: float = 0.0       # 0..1
    brake: float = 0.0          # 0..1
    steer: float = 0.0          # -1..1
    handbrake: bool = False


class VehiclePhysics:
    WHEEL_RADIUS_M = 0.337
    WHEELBASE_M = 2.72
    FRONT_WEIGHT = 0.54
    TRACK_WIDTH_M = 1.58
    CG_HEIGHT_M = 0.54
    FINAL_DRIVE = 3.42
    GEAR_RATIOS = (3.15, 2.18, 1.62, 1.27, 1.00, 0.82)
    IDLE_RPM = 850.0
    REDLINE_RPM = 7600.0
    MAX_FORWARD_MPS = 78.0
    MAX_REVERSE_MPS = 11.0
    AIR_DENSITY = 1.225
    DRAG_AREA = 0.68
    ROLLING_COEFFICIENT = 0.014
    BRAKE_FORCE_N = 14500.0
    REVERSE_FORCE_N = 4200.0
    GRAVITY = 9.80665

    def __init__(self, x: float = 0.0, y: float = -120.0,
                 heading: float = 0.0,
                 car_id: str = "street_gt") -> None:
        from .cars import CAR_SPECS, get_car_spec
        valid_car_id = car_id if car_id in CAR_SPECS else "street_gt"
        spec = get_car_spec(valid_car_id)
        self.car_id = valid_car_id
        self.MASS_KG = float(spec["mass_kg"])
        self.MAX_FORWARD_MPS = float(spec["max_speed_mps"])
        self.TORQUE_MULTIPLIER = float(spec["torque_multiplier"])
        self.GRIP_MULTIPLIER = float(spec["grip_multiplier"])
        self.x, self.y, self.heading = float(x), float(y), float(heading)
        self.speed = 0.0
        self.lateral_speed = 0.0
        self.yaw_rate = 0.0
        self.steer_angle = 0.0
        self.gear = 1
        self.transmission_mode = "automatic"
        self.rpm = self.IDLE_RPM
        self.throttle = 0.0
        self.brake = 0.0
        self.handbrake = False
        self.on_track = True
        self.distance_m = 0.0
        self.longitudinal_accel = 0.0
        self.lateral_accel = 0.0
        self.slip_angle = 0.0
        self.body_roll = 0.0
        self.body_pitch = 0.0
        self.front_load_n = self.MASS_KG * self.GRAVITY * self.FRONT_WEIGHT
        self.rear_load_n = self.MASS_KG * self.GRAVITY * (1.0 - self.FRONT_WEIGHT)

    @staticmethod
    def _clamp(value: float, low: float, high: float) -> float:
        return max(low, min(high, value))

    @staticmethod
    def _lerp(current: float, target: float, amount: float) -> float:
        return current + (target - current) * min(1.0, max(0.0, amount))

    def _torque_nm(self, rpm: float) -> float:
        points = ((850.0, 250.0), (1800.0, 335.0), (3200.0, 390.0),
                  (4800.0, 410.0), (6100.0, 385.0), (7600.0, 315.0))
        rpm = self._clamp(rpm, points[0][0], points[-1][0])
        for (r0, t0), (r1, t1) in zip(points, points[1:]):
            if rpm <= r1:
                return (t0 + (t1 - t0) * (rpm - r0) / (r1 - r0)) * self.TORQUE_MULTIPLIER
        return points[-1][1] * self.TORQUE_MULTIPLIER

    def _calculate_rpm(self) -> float:
        if abs(self.speed) < 1.0:
            return self.IDLE_RPM + self.throttle * 1100.0
        ratio = self.GEAR_RATIOS[self.gear - 1] * self.FINAL_DRIVE
        wheel_rpm = abs(self.speed) / (2.0 * math.pi * self.WHEEL_RADIUS_M) * 60.0
        # A small virtual clutch slip prevents an unrealistic RPM drop at low speed.
        coupled = wheel_rpm * ratio
        return self._clamp(coupled, self.IDLE_RPM, self.REDLINE_RPM)

    def set_transmission_mode(self, mode: str) -> None:
        if mode not in ("automatic", "manual"):
            raise ValueError("Transmission mode must be automatic or manual")
        self.transmission_mode = mode

    def shift_up(self) -> None:
        if self.gear < len(self.GEAR_RATIOS):
            self.gear += 1
            self.rpm = self._calculate_rpm()

    def shift_down(self) -> None:
        if self.gear > 1:
            self.gear -= 1
            self.rpm = self._calculate_rpm()

    def _shift_if_needed(self) -> None:
        self.rpm = self._calculate_rpm()
        if self.transmission_mode != "automatic":
            return
        if self.rpm > 6900.0 and self.gear < len(self.GEAR_RATIOS):
            self.gear += 1
        elif self.rpm < 2050.0 and self.gear > 1 and self.speed > 8.0:
            self.gear -= 1
        self.rpm = self._calculate_rpm()

    def _surface_grip(self) -> float:
        return (1.0 if self.on_track else 0.58) * self.GRIP_MULTIPLIER

    def update(self, controls: Controls, dt: float) -> None:
        dt = self._clamp(float(dt), 0.0, 1.0 / 30.0)
        if dt <= 0.0:
            return

        throttle = self._clamp(float(controls.throttle), 0.0, 1.0)
        brake = self._clamp(float(controls.brake), 0.0, 1.0)
        steer = self._clamp(float(controls.steer), -1.0, 1.0)
        handbrake = bool(controls.handbrake)
        self.throttle, self.brake, self.handbrake = throttle, brake, handbrake

        self._shift_if_needed()
        old_speed = self.speed
        mass = self.MASS_KG
        speed_abs = abs(self.speed)

        # Longitudinal forces: engine, service brakes, rolling resistance and aero drag.
        drive_force = 0.0
        if throttle > 0.0:
            if self.speed < -0.35:
                drive_force = min(self.REVERSE_FORCE_N, mass * 13.0) * throttle
            else:
                ratio = self.GEAR_RATIOS[self.gear - 1] * self.FINAL_DRIVE
                engine_force = self._torque_nm(self.rpm) * ratio * 0.88 / self.WHEEL_RADIUS_M
                drive_force = min(engine_force, mass * 8.5) * throttle
                if not self.on_track:
                    drive_force *= 0.78

        brake_force = self.BRAKE_FORCE_N * brake
        if handbrake:
            brake_force += 5200.0
        if abs(self.speed) > 0.05:
            brake_direction = math.copysign(1.0, self.speed)
            braking = brake_force * brake_direction
        else:
            braking = 0.0

        aero_drag = 0.5 * self.AIR_DENSITY * self.DRAG_AREA * self.speed * abs(self.speed)
        rolling = self.ROLLING_COEFFICIENT * mass * self.GRAVITY
        rolling_force = math.copysign(rolling, self.speed) if abs(self.speed) > 0.08 else 0.0
        net_force = drive_force - braking - aero_drag - rolling_force
        self.longitudinal_accel = self._clamp(net_force / mass, -14.0, 9.0)

        # Brake input from rest selects reverse; throttle from reverse returns forward.
        if abs(self.speed) <= 0.35 and brake > 0.0 and throttle <= 0.01:
            self.longitudinal_accel = -self.REVERSE_FORCE_N / mass * brake
        self.speed += self.longitudinal_accel * dt
        self.speed = self._clamp(self.speed, -self.MAX_REVERSE_MPS, self.MAX_FORWARD_MPS)
        if old_speed * self.speed < 0.0 and throttle <= 0.01:
            self.speed = 0.0

        self._shift_if_needed()
        speed_abs = abs(self.speed)
        # Steering authority falls with speed; steering input is filtered to avoid snaps.
        max_steer = math.radians(35.0 - 22.0 * min(1.0, speed_abs / 62.0))
        target_steer = steer * max_steer
        self.steer_angle = self._lerp(self.steer_angle, target_steer, dt * 9.0)

        grip = max(0.22, self._surface_grip())
        # Weight transfer estimates are exposed for body animation and tyre loading.
        longitudinal_transfer = mass * self.longitudinal_accel * self.CG_HEIGHT_M / self.WHEELBASE_M
        lateral_transfer = mass * self.lateral_accel * self.CG_HEIGHT_M / self.TRACK_WIDTH_M
        static_front = mass * self.GRAVITY * self.FRONT_WEIGHT
        self.front_load_n = max(static_front * 0.35,
                                static_front - longitudinal_transfer)
        self.rear_load_n = max(mass * self.GRAVITY * 0.12,
                               mass * self.GRAVITY - self.front_load_n)

        # Bicycle-model yaw target with a speed-dependent stability correction.
        wheelbase_yaw = (self.speed / self.WHEELBASE_M) * math.tan(self.steer_angle)
        desired_lateral = self.speed * wheelbase_yaw
        lateral_limit = grip * self.GRAVITY * 0.92
        if handbrake:
            lateral_limit *= 0.62
        desired_lateral = self._clamp(desired_lateral, -lateral_limit, lateral_limit)

        # Lateral velocity is a state, so releasing steering lets a slide settle naturally.
        lateral_response = 4.2 if handbrake else 7.5
        lateral_accel_target = (desired_lateral - self.lateral_speed) * lateral_response
        max_lateral_accel = grip * self.GRAVITY * (0.72 if handbrake else 1.08)
        self.lateral_accel = self._clamp(lateral_accel_target,
                                         -max_lateral_accel, max_lateral_accel)
        self.lateral_speed += self.lateral_accel * dt

        # Slip angle and rear-axle grip loss create controllable oversteer under handbrake.
        self.slip_angle = math.atan2(self.lateral_speed, max(1.0, speed_abs))
        rear_grip = grip * (0.30 if handbrake else 1.0)
        front_grip = grip * (0.96 if handbrake else 1.0)
        yaw_target = wheelbase_yaw * front_grip
        if speed_abs > 2.0:
            drift_factor = self._clamp(abs(self.slip_angle) / 0.42, 0.0, 1.0)
            yaw_target += math.copysign(drift_factor * 0.55, self.lateral_speed) if abs(self.lateral_speed) > 0.15 else 0.0
        self.yaw_rate = self._lerp(self.yaw_rate, yaw_target,
                                   dt * (5.0 if handbrake else 8.0))
        self.heading += self.yaw_rate * dt

        # Body attitude is smoothed and available to the vehicle renderer.
        target_pitch = self._clamp(-self.longitudinal_accel * 0.010, -0.10, 0.12)
        target_roll = self._clamp(-self.lateral_accel * 0.008, -0.10, 0.10)
        self.body_pitch = self._lerp(self.body_pitch, target_pitch, dt * 5.0)
        self.body_roll = self._lerp(self.body_roll, target_roll, dt * 6.0)

        forward_x, forward_y = -math.sin(self.heading), math.cos(self.heading)
        right_x, right_y = math.cos(self.heading), math.sin(self.heading)
        dx = (forward_x * self.speed + right_x * self.lateral_speed) * dt
        dy = (forward_y * self.speed + right_y * self.lateral_speed) * dt
        self.x += dx
        self.y += dy
        self.distance_m += math.hypot(dx, dy)
        self._shift_if_needed()

    def reset(self, x: float = 0.0, y: float = -120.0,
              heading: float = 0.0) -> None:
        self.__init__(x=x, y=y, heading=heading, car_id=self.car_id)

    @property
    def speed_kmh(self) -> float:
        return abs(self.speed) * 3.6

    @property
    def steering_wheel_degrees(self) -> float:
        return math.degrees(self.steer_angle) * 14.0

    def snapshot(self) -> dict[str, float | int | bool]:
        return {
            "x": self.x, "y": self.y, "heading": self.heading,
            "speed": self.speed, "speed_kmh": self.speed_kmh,
            "gear": self.gear, "rpm": self.rpm,
            "on_track": self.on_track,
        }
